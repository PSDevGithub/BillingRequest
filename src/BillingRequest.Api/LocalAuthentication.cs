using System.Security.Claims;
using System.Text.Encodings.Web;
using BillingRequest.Application;
using BillingRequest.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
namespace BillingRequest.Api;

// The host refuses Production startup and listens only on loopback. No client-supplied actor or role.
public sealed class LocalAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(BillingClaims.Subject, "local-developer"), new Claim(BillingClaims.DisplayName, "local-developer"), new Claim(BillingClaims.Role, "Developer")], Scheme.Name, BillingClaims.DisplayName, BillingClaims.Role));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
    }
}
public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public int? LegacyUserType => int.TryParse(accessor.HttpContext?.User.FindFirstValue(BillingClaims.LegacyUserType), out var value) ? value : null;
    public string? LegacyStaffRole => accessor.HttpContext?.User.FindFirstValue(BillingClaims.LegacyStaffRole);
    public string Id => accessor.HttpContext?.User.FindFirstValue(BillingClaims.Subject) ?? throw new InvalidOperationException("Nincs hitelesített felhasználó.");
    public string DisplayName => accessor.HttpContext?.User.FindFirstValue(BillingClaims.DisplayName) ?? Id;
    public UserRole Role => Enum.Parse<UserRole>(accessor.HttpContext?.User.FindFirstValue(BillingClaims.Role)!);
}
