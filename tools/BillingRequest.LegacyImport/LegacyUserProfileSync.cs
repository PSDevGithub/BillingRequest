using System.Security.Cryptography;
using System.Text.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BillingRequest.LegacyImport;

public sealed record LegacyUserProfilePackage(string Version, DateTimeOffset ExportedAt, IReadOnlyList<LegacyUserProfileRow> Users);
public sealed record LegacyUserProfileRow(int StaffId, string DisplayName, string UserName, string Email, string Pmsa, string Position, int? RegisteredType);
public sealed record LegacyUserProfileImportResult(int Source, int Inserted, int Updated, int Removed, int Unchanged, string Sha256);

public static class LegacyUserProfileSync
{
    public static async Task<LegacyUserProfilePackage> Export(string connectionString)
    {
        var users = new List<LegacyUserProfileRow>();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT staff.ID, COALESCE(NULLIF(staff.FullName, ''), NULLIF(staff.FullName_AI, ''), CONVERT(nvarchar(20), staff.ID)),
                   COALESCE(staff.[Windows user name], ''), COALESCE(staff.[E-mail address - PS internal], ''),
                   COALESCE(staff.PMSA, ''), COALESCE(staff.Position, ''), registered.ID_Type
            FROM PSDEV1.PS_Intranet_Latest.dbo.view_hrStaffPositionHistory_Actual staff
            OUTER APPLY (
                SELECT TOP (1) roleType.ID_Type
                FROM dbo.UserRole userRole
                LEFT JOIN dbo.RoleType roleType ON roleType.ID_Type = userRole.ID_RoleType
                WHERE userRole.ID_hrStaff = staff.ID
                ORDER BY userRole.ID
            ) registered
            ORDER BY staff.ID
            """;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            users.Add(new(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.IsDBNull(6) ? null : reader.GetInt32(6)));
        if (users.Count < 1000 || users.Select(x => x.StaffId).Distinct().Count() != users.Count)
            throw new InvalidDataException("A legacy felhasználótörzs üres vagy ismétlődő azonosítót tartalmaz.");
        return new("1.0", DateTimeOffset.UtcNow, users);
    }

    public static async Task<LegacyUserProfileImportResult> Import(BillingDbContext db, LegacyUserProfilePackage package, byte[] packageBytes)
    {
        if (package.Version != "1.0" || package.Users.Count < 1000 || package.Users.Select(x => x.StaffId).Distinct().Count() != package.Users.Count)
            throw new InvalidDataException("Érvénytelen legacy felhasználócsomag.");
        var existing = await db.UserProfiles.ToDictionaryAsync(x => x.Subject);
        if (existing.Count > 0 && package.Users.Count < existing.Count * 0.9)
            throw new InvalidDataException("A legacy felhasználócsomag váratlanul hiányos; törlés nem történt.");
        var sourceSubjects = package.Users.Select(x => x.StaffId.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToHashSet(StringComparer.Ordinal);
        var inserted = 0; var updated = 0; var unchanged = 0;
        foreach (var row in package.Users)
        {
            var subject = row.StaffId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var mapped = Map(row, package.ExportedAt);
            if (!existing.TryGetValue(subject, out var profile)) { db.UserProfiles.Add(mapped); inserted++; continue; }
            if (Equal(profile, mapped)) { unchanged++; continue; }
            profile.DisplayName = mapped.DisplayName; profile.UserName = mapped.UserName; profile.Email = mapped.Email;
            if (!profile.RoleManagedManually) { profile.Role = mapped.Role; profile.LegacyUserType = mapped.LegacyUserType; }
            profile.LegacyStaffRole = mapped.LegacyStaffRole;
            profile.IsRegisteredOverride = mapped.IsRegisteredOverride; profile.LastSyncedAt = mapped.LastSyncedAt; updated++;
        }
        var removedProfiles = existing.Values.Where(x => !x.RoleManagedManually && !sourceSubjects.Contains(x.Subject)).ToArray();
        db.UserProfiles.RemoveRange(removedProfiles);
        await db.SaveChangesAsync();
        return new(package.Users.Count, inserted, updated, removedProfiles.Length, unchanged, Convert.ToHexString(SHA256.HashData(packageBytes)));
    }

    public static UserProfile Map(LegacyUserProfileRow row, DateTimeOffset syncedAt)
    {
        var legacyType = row.RegisteredType ?? row.Pmsa switch { "Senior" => 2, "Manager" => 3, "Partner" => -1, _ => 1 };
        var role = legacyType switch
        {
            -1 => UserRole.Supervisor,
            0 => UserRole.Administrator,
            1 => UserRole.Assistant,
            2 => UserRole.Senior,
            3 => UserRole.Manager,
            4 => UserRole.Finance,
            5 => UserRole.Dispatch,
            _ => UserRole.Supervisor
        };
        var legacyStaffRole = row.Pmsa == "Manager" && row.Position.Contains("Partner", StringComparison.OrdinalIgnoreCase)
            ? "Partner" : row.Pmsa == "Partner" ? "MPartner" : row.Pmsa;
        return new UserProfile
        {
            Subject = row.StaffId.ToString(System.Globalization.CultureInfo.InvariantCulture), DisplayName = row.DisplayName.Trim(),
            UserName = row.UserName.Trim(), Email = row.Email.Trim(), Role = role, LegacyUserType = legacyType,
            LegacyStaffRole = legacyStaffRole, IsRegisteredOverride = row.RegisteredType.HasValue, LastSyncedAt = syncedAt
        };
    }

    private static bool Equal(UserProfile x, UserProfile y) => x.DisplayName == y.DisplayName && x.UserName == y.UserName && x.Email == y.Email
        && (x.RoleManagedManually || x.Role == y.Role && x.LegacyUserType == y.LegacyUserType) && x.LegacyStaffRole == y.LegacyStaffRole && x.IsRegisteredOverride == y.IsRegisteredOverride;
}
