using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

namespace BillingRequest.Client.Services;

public sealed class BillingAuthorizationHandler : AuthorizationMessageHandler
{
    public BillingAuthorizationHandler(IAccessTokenProvider provider, NavigationManager navigation, IConfiguration configuration)
        : base(provider, navigation)
    {
        ConfigureHandler([configuration["BillingApi:BaseUrl"]!],
            configuration.GetSection("Authentication:DefaultScopes").Get<string[]>() ?? []);
        InnerHandler = new HttpClientHandler();
    }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try { return await base.SendAsync(request, cancellationToken); }
        catch (AccessTokenNotAvailableException exception)
        {
            exception.Redirect();
            throw new HttpRequestException("Bejelentkezés szükséges.", exception, System.Net.HttpStatusCode.Unauthorized);
        }
    }
}
