using BillingRequest.Contracts;

namespace BillingRequest.Domain;

public static class ResponsibilityPolicy
{
    public static bool IsResponsible(MasterDataInput? job, string subject)
    {
        if (job is null || string.IsNullOrWhiteSpace(subject)) return false;
        return new[] { job.ManagerId, job.RegionalManagerId, job.SeniorId, job.InvoiceResponsibleId }
            .Any(id => string.Equals(id, subject, StringComparison.OrdinalIgnoreCase));
    }

    public static IReadOnlyList<ResponsiblePerson> People(MasterDataInput? job, UserRole role, int? legacyUserType = null, string? legacyStaffRole = null)
    {
        if (job is null) return [];
        var useSenior = legacyUserType.HasValue
            ? legacyUserType is >= -1 and < 5 && legacyStaffRole is "Manager" or "Assistant"
            : role is UserRole.Manager or UserRole.Assistant;
        ResponsiblePerson[] candidates = useSenior
            ? [new(job.SeniorId, job.SeniorName), new(job.InvoiceResponsibleId, job.InvoiceResponsibleName)]
            : [new(job.ManagerId, job.ManagerName), new(job.RegionalManagerId, job.RegionalManagerName)];
        return candidates.Where(x => !string.IsNullOrWhiteSpace(x.Id) && !string.IsNullOrWhiteSpace(x.Name))
            .DistinctBy(x => x.Id).ToArray();
    }
    public static bool MatchesOther(MasterDataInput? job, UserRole role, int? legacyUserType = null)
        => (legacyUserType.HasValue ? legacyUserType is >= -1 and < 5 : role is not (UserRole.Finance or UserRole.Dispatch))
            || string.IsNullOrEmpty(job?.ManagerName);
}
