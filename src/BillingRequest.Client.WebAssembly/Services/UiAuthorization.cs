using BillingRequest.Contracts;

namespace BillingRequest.Client.Services;

public static class UiAuthorization
{
    public static bool CanCreate(UserRole role) => UserRolePolicy.CanCreate(role);
    public static bool CanApprove(UserRole role) => UserRolePolicy.IsAdministrator(role) || role is UserRole.Manager or UserRole.Senior;
    public static bool CanExport(UserRole role) => UserRolePolicy.IsAdministrator(role) || role == UserRole.Finance;
    public static bool CanEmail(UserRole role) => UserRolePolicy.IsAdministrator(role) || role == UserRole.Finance;
    public static bool CanPost(UserRole role) => UserRolePolicy.IsAdministrator(role) || role == UserRole.Dispatch;
}
