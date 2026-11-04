extern alias ClientApp;

using BillingRequest.Contracts;
using UiAuthorization = ClientApp::BillingRequest.Client.Services.UiAuthorization;

namespace BillingRequest.Tests;

public sealed class Br07UiAuthorizationTests
{
    [Theory]
    [InlineData(UserRole.Administrator, true, true, true, true, true)]
    [InlineData(UserRole.Developer, true, true, true, true, true)]
    [InlineData(UserRole.Assistant, true, false, false, false, false)]
    [InlineData(UserRole.Manager, true, true, false, false, false)]
    [InlineData(UserRole.Senior, true, true, false, false, false)]
    [InlineData(UserRole.Finance, false, false, true, true, false)]
    [InlineData(UserRole.Dispatch, false, false, false, false, true)]
    public void ActionVisibilityMatchesServerRolePolicy(UserRole role, bool create, bool approve, bool export, bool email, bool post)
    {
        Assert.Equal(create, UiAuthorization.CanCreate(role));
        Assert.Equal(approve, UiAuthorization.CanApprove(role));
        Assert.Equal(export, UiAuthorization.CanExport(role));
        Assert.Equal(email, UiAuthorization.CanEmail(role));
        Assert.Equal(post, UiAuthorization.CanPost(role));
    }
}
