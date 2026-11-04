using System.ComponentModel.DataAnnotations;
using BillingRequest.Application;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using Microsoft.EntityFrameworkCore;

namespace BillingRequest.Infrastructure;

public sealed class DeveloperAdministrationService(BillingDbContext db, ICurrentUser currentUser, TimeProvider clock)
{
    public async Task<IReadOnlyList<UserProfileDto>> Users(CancellationToken ct)
    {
        Developer();
        return await db.UserProfiles.AsNoTracking().Where(x => x.IsRegisteredOverride || x.RoleManagedManually)
            .OrderBy(x => x.DisplayName).ThenBy(x => x.Subject)
            .Select(x => new UserProfileDto(x.Subject, x.DisplayName, x.UserName, x.Email, x.Role, x.LegacyUserType, x.LegacyStaffRole, x.IsRegisteredOverride, x.RoleManagedManually, x.LastSyncedAt))
            .ToListAsync(ct);
    }

    public async Task<UserProfileDto> SaveUser(string? subject, SaveUserProfile input, CancellationToken ct)
    {
        Developer();
        Validate(input);
        var key = input.Subject.Trim();
        if (subject != null && !string.Equals(subject, key, StringComparison.Ordinal))
            throw new BusinessException("A felhasználó azonosítója nem módosítható.");
        var entity = await db.UserProfiles.SingleOrDefaultAsync(x => x.Subject == key, ct);
        if (subject == null && entity is { IsRegisteredOverride: true } or { RoleManagedManually: true }) throw new BusinessException("Ezzel az azonosítóval már létezik jogosultság.", 409);
        if (subject != null && entity == null) throw new BusinessException("A felhasználó nem található.", 404);
        var created = entity == null;
        entity ??= new UserProfile { Subject = key, LastSyncedAt = clock.GetUtcNow() };
        if (entity.Subject == currentUser.Id && entity.Role == UserRole.Developer && input.Role != UserRole.Developer)
            await EnsureAnotherDeveloper(entity.Subject, ct);
        entity.DisplayName = input.DisplayName.Trim();
        entity.UserName = input.UserName.Trim();
        entity.Email = input.Email.Trim();
        entity.Role = input.Role;
        entity.LegacyUserType = LegacyType(input.Role);
        entity.RoleManagedManually = true;
        if (created) db.UserProfiles.Add(entity);
        await db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task DeleteUser(string subject, CancellationToken ct)
    {
        Developer();
        var entity = await db.UserProfiles.SingleOrDefaultAsync(x => x.Subject == subject, ct)
            ?? throw new BusinessException("A felhasználó nem található.", 404);
        if (entity.Subject == currentUser.Id) throw new BusinessException("A saját Developer hozzáférés nem törölhető.", 409);
        if (entity.Role == UserRole.Developer) await EnsureAnotherDeveloper(entity.Subject, ct);
        db.JobAccess.RemoveRange(db.JobAccess.Where(x => x.Subject == entity.Subject));
        if (entity.IsRegisteredOverride || entity.RoleManagedManually)
        {
            var (role, legacyType) = InheritedRole(entity.LegacyStaffRole);
            entity.Role = role; entity.LegacyUserType = legacyType;
            entity.IsRegisteredOverride = false; entity.RoleManagedManually = false;
        }
        else db.UserProfiles.Remove(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<GenerationRunDto>> GenerationRuns(int count, CancellationToken ct)
    {
        Developer();
        if (count is < 1 or > 500) throw new BusinessException("A találati korlát 1 és 500 közötti lehet.");
        var source = db.GenerationRuns.AsNoTracking();
        var runs = db.Database.IsSqlServer()
            ? await source.OrderByDescending(x => x.StartedAt).Take(count).ToListAsync(ct)
            : (await source.ToListAsync(ct)).OrderByDescending(x => x.StartedAt).Take(count).ToList();
        return runs.Select(x => new GenerationRunDto(x.Id, x.StartedAt, x.CompletedAt, x.AsOf, x.Trigger, x.Actor, x.Status, x.GeneratedCount, x.Error)).ToArray();
    }

    public async Task<PagedResult<AuditLogDto>> Audit(AuditLogQuery query, CancellationToken ct)
    {
        Developer();
        if (query.Page is < 1 or > 100000 || query.PageSize is < 1 or > 500) throw new BusinessException("Érvénytelen lapozás.");
        var source = db.ApplicationAuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Actor)) source = source.Where(x => x.Actor.Contains(query.Actor) || x.ActorName.Contains(query.Actor));
        if (!string.IsNullOrWhiteSpace(query.Action)) source = source.Where(x => x.Action.Contains(query.Action));
        if (!string.IsNullOrWhiteSpace(query.TargetType)) source = source.Where(x => x.TargetType == query.TargetType);
        if (!string.IsNullOrWhiteSpace(query.TargetId)) source = source.Where(x => x.TargetId == query.TargetId);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");
        DateTimeOffset? fromUtc = query.From is { } from ? TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(from.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified), zone) : null;
        DateTimeOffset? toUtc = query.To is { } to ? TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(to.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified), zone) : null;
        if (db.Database.IsSqlServer())
        {
            if (fromUtc != null) source = source.Where(x => x.At >= fromUtc);
            if (toUtc != null) source = source.Where(x => x.At < toUtc);
        }
        int total; List<ApplicationAuditLog> rows;
        if (db.Database.IsSqlServer())
        {
            total = await source.CountAsync(ct);
            rows = await source.OrderByDescending(x => x.At).ThenByDescending(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);
        }
        else
        {
            var materialized = await source.ToListAsync(ct);
            if (fromUtc != null) materialized = materialized.Where(x => x.At >= fromUtc).ToList();
            if (toUtc != null) materialized = materialized.Where(x => x.At < toUtc).ToList();
            total = materialized.Count;
            rows = materialized.OrderByDescending(x => x.At).ThenByDescending(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();
        }
        var items = rows.Select(x => new AuditLogDto(x.Id, x.At, x.Actor, x.ActorName, x.Method, x.Path, x.Action, x.TargetType, x.TargetId, x.StatusCode, x.DurationMs)).ToArray();
        return new(items, total, query.Page, query.PageSize);
    }

    private void Developer()
    {
        if (!UserRolePolicy.IsDeveloper(currentUser.Role)) throw new BusinessException("Developer jogosultság szükséges.", 403);
    }
    private async Task EnsureAnotherDeveloper(string except, CancellationToken ct)
    {
        if (!await db.UserProfiles.AnyAsync(x => x.Subject != except && x.Role == UserRole.Developer, ct))
            throw new BusinessException("Az utolsó Developer hozzáférés nem szüntethető meg.", 409);
    }
    private static void Validate(SaveUserProfile input)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true) || !Enum.IsDefined(input.Role))
            throw new BusinessException(string.Join(" ", errors.Select(x => x.ErrorMessage).Where(x => x != null)) is { Length: > 0 } message ? message : "Érvénytelen felhasználói adatok.");
        if (input.Subject.Trim().Length == 0 || input.Subject.Any(char.IsControl)) throw new BusinessException("A felhasználói azonosító kötelező.");
    }
    private static int LegacyType(UserRole role) => role switch
    {
        UserRole.Developer or UserRole.Administrator => 0,
        UserRole.Assistant => 1,
        UserRole.Senior => 2,
        UserRole.Manager => 3,
        UserRole.Finance => 4,
        UserRole.Dispatch => 5,
        _ => -1
    };
    private static (UserRole Role, int LegacyType) InheritedRole(string staffRole) => staffRole switch
    {
        "Senior" => (UserRole.Senior, 2),
        "Manager" or "Partner" => (UserRole.Manager, 3),
        "MPartner" => (UserRole.Supervisor, -1),
        _ => (UserRole.Assistant, 1)
    };
    private static UserProfileDto Map(UserProfile x) => new(x.Subject, x.DisplayName, x.UserName, x.Email, x.Role, x.LegacyUserType, x.LegacyStaffRole, x.IsRegisteredOverride, x.RoleManagedManually, x.LastSyncedAt);
}

public sealed class GenerationExecutionService(BillingDbContext db, BillingService billing, ICurrentUser user, TimeProvider clock)
{
    public async Task<GenerationResult> RunManual(DateOnly asOf, CancellationToken ct)
    {
        var run = new GenerationRun { StartedAt = clock.GetUtcNow(), AsOf = asOf, Trigger = "Manual", Actor = user.Id, Status = GenerationRunStatus.Running };
        db.GenerationRuns.Add(run); await db.SaveChangesAsync(ct);
        try
        {
            var result = await billing.Generate(asOf, ct);
            run.Status = result.Errors.Count == 0 ? GenerationRunStatus.Succeeded : GenerationRunStatus.CompletedWithErrors;
            run.GeneratedCount = result.Created; run.CompletedAt = clock.GetUtcNow(); run.Error = FormatErrors(result.Errors);
            await db.SaveChangesAsync(ct); return result;
        }
        catch (Exception exception)
        {
            db.ChangeTracker.Clear();
            var failed = await db.GenerationRuns.SingleAsync(x => x.Id == run.Id, CancellationToken.None);
            failed.Status = GenerationRunStatus.Failed; failed.CompletedAt = clock.GetUtcNow(); failed.Error = Limit(exception.Message, 2000);
            await db.SaveChangesAsync(CancellationToken.None); throw;
        }
    }
    private static string FormatErrors(IReadOnlyList<string> errors) => errors.Count == 0 ? "" : Limit($"{errors.Count} rule hiba:{Environment.NewLine}{string.Join(Environment.NewLine, errors)}", 2000);
    private static string Limit(string value, int length) => value.Length <= length ? value : value[..length];
}
