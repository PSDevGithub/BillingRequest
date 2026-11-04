using System.Security.Claims;
using BillingRequest.Contracts;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BillingRequest.Api;

public static class BillingClaims
{
    public const string Subject = "billing_subject";
    public const string Role = "billing_role";
    public const string DisplayName = "billing_display_name";
    public const string LegacyUserType = "billing_legacy_user_type";
    public const string LegacyStaffRole = "billing_legacy_pmsa";
}

public sealed class EnterpriseIdentityOptions
{
    public string SubjectClaim { get; set; } = "sub";
    public string DisplayNameClaim { get; set; } = "name";
    public string GroupClaim { get; set; } = "groups";
    public string ActiveClaim { get; set; } = "account_enabled";
    public string LegacyUserTypeClaim { get; set; } = "billing_legacy_user_type";
    public string LegacyStaffRoleClaim { get; set; } = "billing_legacy_pmsa";
    public string? DirectRoleClaim { get; set; }
    public bool RequireActiveClaim { get; set; } = true;
    public bool UseLegacyUserProfiles { get; set; }
    public Dictionary<string, UserRole> GroupRoles { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class LegacyUserIdentityResolver(BillingDbContext db)
{
    public async Task<(bool Success, string Error)> Map(ClaimsPrincipal principal, EnterpriseIdentityOptions options, CancellationToken ct)
    {
        var identity = principal.Identity as ClaimsIdentity;
        var subject = principal.FindFirstValue(options.SubjectClaim);
        if (identity == null || string.IsNullOrWhiteSpace(subject)) return (false, "Hiányzó subject claim.");
        var profile = await db.UserProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.Subject == subject, ct);
        if (profile == null) return (false, "A felhasználó nem szerepel a BillingRequest jogosultsági törzsében.");
        EnterpriseIdentityMapper.Replace(identity, BillingClaims.Subject, profile.Subject);
        EnterpriseIdentityMapper.Replace(identity, BillingClaims.Role, profile.Role.ToString());
        EnterpriseIdentityMapper.Replace(identity, BillingClaims.DisplayName, profile.DisplayName);
        EnterpriseIdentityMapper.Replace(identity, BillingClaims.LegacyUserType, profile.LegacyUserType.ToString(System.Globalization.CultureInfo.InvariantCulture));
        EnterpriseIdentityMapper.Replace(identity, BillingClaims.LegacyStaffRole, profile.LegacyStaffRole);
        return (true, "");
    }
}

public static class EnterpriseIdentityMapper
{
    private static readonly string[] ActiveValues = ["1", "true", "active", "enabled"];

    public static bool TryMap(ClaimsPrincipal principal, EnterpriseIdentityOptions options, out string error)
    {
        error = "";
        var identity = principal.Identity as ClaimsIdentity;
        var subject = principal.FindFirstValue(options.SubjectClaim);
        if (identity == null || string.IsNullOrWhiteSpace(subject)) return Fail("Hiányzó subject claim.", out error);

        if (options.RequireActiveClaim)
        {
            var active = principal.FindFirstValue(options.ActiveClaim);
            if (string.IsNullOrWhiteSpace(active) || !ActiveValues.Contains(active, StringComparer.OrdinalIgnoreCase))
                return Fail("A felhasználó nem aktív.", out error);
        }

        var roles = principal.FindAll(options.GroupClaim)
            .Select(x => x.Value)
            .Where(options.GroupRoles.ContainsKey)
            .Select(x => options.GroupRoles[x])
            .ToHashSet();
        if (!string.IsNullOrWhiteSpace(options.DirectRoleClaim))
        {
            foreach (var claim in principal.FindAll(options.DirectRoleClaim))
                if (Enum.TryParse<UserRole>(claim.Value, true, out var role) && Enum.IsDefined(role)) roles.Add(role);
        }
        if (roles.Count != 1) return Fail(roles.Count == 0 ? "Nincs BillingRequest szerepkör." : "Többértelmű BillingRequest szerepkör.", out error);

        Replace(identity, BillingClaims.Subject, subject);
        Replace(identity, BillingClaims.Role, roles.Single().ToString());
        Replace(identity, BillingClaims.DisplayName, principal.FindFirstValue(options.DisplayNameClaim) ?? subject);
        CopyOptional(identity, principal, options.LegacyUserTypeClaim, BillingClaims.LegacyUserType, value => int.TryParse(value, out _));
        CopyOptional(identity, principal, options.LegacyStaffRoleClaim, BillingClaims.LegacyStaffRole, value => !string.IsNullOrWhiteSpace(value));
        return true;
    }

    internal static void Replace(ClaimsIdentity identity, string type, string value)
    {
        foreach (var old in identity.FindAll(type).ToArray()) identity.RemoveClaim(old);
        identity.AddClaim(new Claim(type, value));
    }

    private static void CopyOptional(ClaimsIdentity identity, ClaimsPrincipal principal, string source, string target, Func<string, bool> valid)
    {
        var value = principal.FindFirstValue(source);
        foreach (var old in identity.FindAll(target).ToArray()) identity.RemoveClaim(old);
        if (!string.IsNullOrWhiteSpace(value) && valid(value)) identity.AddClaim(new Claim(target, value));
    }

    private static bool Fail(string message, out string error) { error = message; return false; }
}
