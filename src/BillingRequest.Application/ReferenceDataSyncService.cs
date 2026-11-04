using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using static BillingRequest.Domain.InvoicePolicy;

namespace BillingRequest.Application;

public sealed class ReferenceDataSyncService(IOperationsStore store, IReferenceDataSource source, ICurrentUser user, TimeProvider clock)
{
    public async Task<ReferenceSyncDetails> Run(CancellationToken ct)
    {
        Require(UserRolePolicy.IsAdministrator(user.Role), "Adminisztrátori jogosultság szükséges.", 403);
        var run = new ReferenceSyncRun { SourceSystem = "pending", Status = ReferenceSyncStatus.Running, StartedAt = clock.GetUtcNow() };
        store.Add(run); await store.Save(ct);
        try
        {
            var snapshot = await source.Fetch(ct);
            if (string.IsNullOrWhiteSpace(snapshot.SourceSystem) || snapshot.SourceSystem.Length > 100) throw new InvalidOperationException("Érvénytelen forrásazonosító.");
            run.SourceSystem = snapshot.SourceSystem.Trim();
            await Apply(snapshot, run, ct);
            run.Status = run.Errors == 0 ? ReferenceSyncStatus.Succeeded : ReferenceSyncStatus.PartiallySucceeded;
            run.Message = run.Errors == 0 ? "A szinkron sikeres." : "A hibás sorok elkülönítve; az érintett scope-ok inaktiválása kimaradt.";
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            run.Status = ReferenceSyncStatus.Failed; run.Errors++; run.Message = Short(exception.Message);
            store.Add(new ReferenceSyncError { RunId = run.Id, Scope = "source", SourceKey = "", Message = Short(exception.Message) });
        }
        run.CompletedAt = clock.GetUtcNow(); await store.Save(ct); return await Details(run, ct);
    }

    public async Task<IReadOnlyList<ReferenceSyncRunDto>> Runs(int count, CancellationToken ct)
    {
        Require(UserRolePolicy.IsAdministrator(user.Role), "Adminisztrátori jogosultság szükséges.", 403);
        return (await store.SyncRuns(Math.Clamp(count, 1, 100), ct)).Select(Map).ToArray();
    }
    public async Task<ReferenceSyncDetails> Details(Guid id, CancellationToken ct)
    {
        Require(UserRolePolicy.IsAdministrator(user.Role), "Adminisztrátori jogosultság szükséges.", 403);
        var run = await store.SyncRun(id, ct) ?? throw new BusinessException("A szinkronfutás nem található.", 404);
        return await Details(run, ct);
    }
    private async Task<ReferenceSyncDetails> Details(ReferenceSyncRun run, CancellationToken ct)
        => new(Map(run), (await store.SyncErrors(run.Id, ct)).Select(x => new ReferenceSyncErrorDto(x.Scope, x.SourceKey, x.Message)).ToArray());
    private static ReferenceSyncRunDto Map(ReferenceSyncRun x) => new(x.Id, x.SourceSystem, x.Status.ToString(), x.StartedAt, x.CompletedAt, x.Inserted, x.Updated, x.Inactivated, x.Unchanged, x.Errors, x.Message);

    private async Task Apply(ReferenceDataSnapshot snapshot, ReferenceSyncRun run, CancellationToken ct)
    {
        var now = clock.GetUtcNow(); var existing = await store.MasterForSync(ct);
        var complete = snapshot.CompleteScopes.Distinct().ToArray(); var badScopes = new HashSet<ReferenceSyncScope>();
        var incoming = new Dictionary<(MasterDataKind Kind, string Company, string Code), ReferenceMasterRow>();
        foreach (var row in snapshot.MasterData ?? [])
        {
            if (row?.Input == null) { AddError(run, "master/unknown", "Hiányzó törzsadatsor."); continue; }
            var input = row.Input; var company = input.Company ?? ""; var code = input.Code ?? ""; var scope = new ReferenceSyncScope(input.Kind, company); var key = $"{input.Kind}/{company}/{code}";
            var errors = Validate(input);
            if (errors.Count > 0 || !incoming.TryAdd((input.Kind, company, code), row))
            {
                badScopes.Add(scope); AddError(run, key, errors.Count > 0 ? string.Join("; ", errors) : "Ismételt forráskulcs."); continue;
            }
            var hash = Hash(input); var entity = existing.FirstOrDefault(x => x.Data.Kind == input.Kind && x.Data.Company == company && x.Data.Code == code);
            if (entity != null && entity.SourceSystem != snapshot.SourceSystem) { badScopes.Add(scope); AddError(run, key, $"A kulcsot másik forrás kezeli: {entity.SourceSystem}."); continue; }
            if (entity?.SourceModifiedAt is { } current && row.ModifiedAt is { } incomingDate && incomingDate < current) { badScopes.Add(scope); AddError(run, key, "A forrássor régebbi a már betöltött változatnál."); continue; }
            if (entity == null) { store.Add(new MasterDataEntry { Data = Clone(input), Version = 1, SourceSystem = snapshot.SourceSystem, SourceHash = hash, SourceModifiedAt = row.ModifiedAt, LastSyncedAt = now }); run.Inserted++; }
            else if (entity.SourceHash != hash) { entity.Data = Clone(input); entity.Version++; entity.SourceHash = hash; entity.SourceModifiedAt = row.ModifiedAt; entity.LastSyncedAt = now; run.Updated++; }
            else { entity.LastSyncedAt = now; entity.SourceModifiedAt = row.ModifiedAt ?? entity.SourceModifiedAt; run.Unchanged++; }
        }
        foreach (var scope in complete.Where(x => !badScopes.Contains(x)))
        {
            var keys = incoming.Keys.Where(x => x.Kind == scope.Kind && x.Company == scope.Company).Select(x => x.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var entity in existing.Where(x => x.SourceSystem == snapshot.SourceSystem && x.Data.Kind == scope.Kind && x.Data.Company == scope.Company && x.Data.Active && !keys.Contains(x.Data.Code)))
            { entity.Data.Active = false; entity.Version++; entity.SourceHash = Hash(entity.Data); entity.LastSyncedAt = now; run.Inactivated++; }
        }
        var rateKeys = new HashSet<(string Company, string Currency, DateOnly Date)>();
        foreach (var rate in snapshot.ExchangeRates ?? [])
        {
            if (rate == null) { AddError(run, "rate/unknown", "Hiányzó árfolyamsor."); continue; }
            var key = $"rate/{rate.Company}/{rate.Currency}/{rate.Date:yyyy-MM-dd}";
            if (!rateKeys.Add((rate.Company, rate.Currency, rate.Date))) { AddError(run, key, "Ismételt árfolyam-forráskulcs."); continue; }
            if (!Companies.Contains(rate.Company) || !Currencies.Contains(rate.Currency) || rate.HufPerUnit is <= 0 or >= 1000000 || rate.Date.Year is < 2000 or > 2100 || rate.Currency == "HUF" && rate.HufPerUnit != 1)
            { AddError(run, key, "Érvénytelen árfolyamsor."); continue; }
            var found = (await store.Rates(rate.Company, ct)).FirstOrDefault(x => x.Currency == rate.Currency && x.Date == rate.Date);
            if (found == null) { store.Add(new ExchangeRate { Company = rate.Company, Currency = rate.Currency, Date = rate.Date, HufPerUnit = rate.HufPerUnit, SourceSystem = snapshot.SourceSystem, LastSyncedAt = now }); run.Inserted++; }
            else if (found.HufPerUnit != rate.HufPerUnit) AddError(run, key, "A historikus árfolyam eltér; nem írható felül.");
            else { found.LastSyncedAt = now; run.Unchanged++; }
        }
    }
    private void AddError(ReferenceSyncRun run, string key, string message) { run.Errors++; store.Add(new ReferenceSyncError { RunId = run.Id, Scope = key.Contains('/') ? key[..key.LastIndexOf('/')] : key, SourceKey = key, Message = Short(message) }); }
    private static List<string> Validate(MasterDataInput input)
    {
        var results = new List<ValidationResult>(); Validator.TryValidateObject(input, new ValidationContext(input), results, true);
        if (!Enum.IsDefined(input.Kind)) results.Add(new("Ismeretlen típus."));
        if (!Companies.Contains(input.Company)) results.Add(new("Ismeretlen cég."));
        return results.Select(x => x.ErrorMessage ?? "Érvénytelen sor.").ToList();
    }
    private static MasterDataInput Clone(MasterDataInput input) => JsonSerializer.Deserialize<MasterDataInput>(JsonSerializer.Serialize(input))!;
    private static string Hash(MasterDataInput input) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(input))));
    private static string Short(string value) => value.Length <= 1000 ? value : value[..1000];
}
