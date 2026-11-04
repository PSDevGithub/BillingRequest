using BillingRequest.Contracts;
using System.Net.Http.Json;

namespace BillingRequest.Client.Services;

// Only a CSRF token and a public login-mode flag reach the browser. OIDC tokens remain in the API.
public sealed class BrowserSession(HttpClient http)
{
    public bool OidcEnabled { get; private set; }
    public string AntiforgeryToken { get; private set; } = "";

    public async Task Initialize()
    {
        using var response = await http.GetAsync("bff/bootstrap");
        response.EnsureSuccessStatusCode();
        var bootstrap = await response.Content.ReadFromJsonAsync<BrowserBootstrap>()
            ?? throw new HttpRequestException("A munkamenet nem tölthető be.");
        OidcEnabled = bootstrap.OidcEnabled;
        AntiforgeryToken = bootstrap.AntiforgeryToken;
    }
}



public sealed class BrowserApiHandler(BrowserSession session) : DelegatingHandler(new HttpClientHandler())
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get && request.Method != HttpMethod.Head)
            request.Headers.Add("X-BillingRequest-CSRF", session.AntiforgeryToken);
        return base.SendAsync(request, cancellationToken);
    }
}
