using BillingRequest.Contracts;
using static BillingRequest.Domain.InvoicePolicy;

namespace BillingRequest.Domain;

public static class WorkflowPolicy
{
    public static void CanCreate(UserRole role) => Require(UserRolePolicy.CanCreate(role), "Nincs szerkesztési jogosultság.", 403);
    public static void CanEdit(UserRole role, RequestStatus status)
    {
        CanCreate(role);
        Require(status is RequestStatus.Created or RequestStatus.Reverted, "Csak új vagy visszaküldött igény szerkeszthető.", 409);
    }
    public static void CanTransition(UserRole role, RequestStatus from, RequestStatus to, string reason)
    {
        var allowed = (from, to) switch
        {
            (RequestStatus.Created, RequestStatus.Approved) or (RequestStatus.Approved, RequestStatus.Submitted)
                => UserRolePolicy.IsAdministrator(role) || role is UserRole.Manager or UserRole.Senior,
            (RequestStatus.Reverted, RequestStatus.Created) => UserRolePolicy.CanCreate(role),
            (RequestStatus.Created, RequestStatus.NotInvoiced) or (RequestStatus.NotInvoiced, RequestStatus.Created)
                => UserRolePolicy.CanCreate(role),
            (RequestStatus.Approved, RequestStatus.Created) => UserRolePolicy.IsAdministrator(role) || role is UserRole.Manager or UserRole.Senior,
            (RequestStatus.Submitted, RequestStatus.Reverted) => UserRolePolicy.IsAdministrator(role),
            _ => false
        };
        Require(allowed, "Ez a státuszváltás nem engedélyezett.", 409);
        if (to is RequestStatus.Reverted or RequestStatus.Created && from is not (RequestStatus.Reverted or RequestStatus.NotInvoiced))
            Require(!string.IsNullOrWhiteSpace(reason), "Visszaküldéshez indoklás szükséges.");
        // Exported and Completed can only be set by a verified external integration, never a client command.
    }
}
