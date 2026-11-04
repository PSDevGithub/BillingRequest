extern alias ClientApp;
using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.Configuration;
using BillingAuthorizationHandler = ClientApp::BillingRequest.Client.Services.BillingAuthorizationHandler;
using BillingApi = ClientApp::BillingRequest.Client.Services.BillingApi;
namespace BillingRequest.Tests;

public sealed class WebAssemblyHostTests
{
    private sealed class Navigation : NavigationManager
    {
        public string? Destination;
        public Navigation() => Initialize("https://client.test/", "https://client.test/list");
        protected override void NavigateToCore(string uri, bool forceLoad) => Destination = uri;
        protected override void NavigateToCore(string uri, NavigationOptions options) => Destination = uri;
    }
    private sealed class Tokens(bool available) : IAccessTokenProvider
    {
        public ValueTask<AccessTokenResult> RequestAccessToken() => RequestAccessToken(new());
        public ValueTask<AccessTokenResult> RequestAccessToken(AccessTokenRequestOptions options) => ValueTask.FromResult(
            new AccessTokenResult(available ? AccessTokenResultStatus.Success : AccessTokenResultStatus.RequiresRedirect,
                new AccessToken { Value = "test-token", Expires = DateTimeOffset.UtcNow.AddHours(1), GrantedScopes = ["billing"] },
                "authentication/login", new InteractiveRequestOptions { Interaction = InteractionType.SignIn, ReturnUrl = "https://client.test/list" }));
    }
    private sealed class Transport : HttpMessageHandler
    {
        public string? Authorization;
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++; Authorization = request.Headers.Authorization?.ToString();
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([0, 128, 255]) };
            response.Content.Headers.ContentType = new("application/pdf");
            response.Content.Headers.ContentDisposition = new("attachment") { FileNameStar = "számla.pdf" };
            return Task.FromResult(response);
        }
    }
    [Theory]
    [InlineData("https://api.test/api/invoices/1/document", "Bearer test-token")]
    [InlineData("https://foreign.test/api/invoices/1/document", null)]
    [InlineData("https://api.test/other", null)]
    public async Task TokenOnlyGoesToConfiguredApi(string url, string? expected)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
        { ["BillingApi:BaseUrl"] = "https://api.test/api/", ["Authentication:DefaultScopes:0"] = "billing" }).Build();
        using var transport = new Transport();
        using var handler = new BillingAuthorizationHandler(new Tokens(true), new Navigation(), config) { InnerHandler = transport };
        using var http = new HttpClient(handler);
        var api = new BillingApi(http);
        var file = await api.File(url);
        Assert.Equal(expected, transport.Authorization);
        Assert.Equal(new byte[] { 0, 128, 255 }, file.Content);
        Assert.Equal("számla.pdf", file.Name);
        Assert.Equal("application/pdf", file.ContentType);
    }
    [Fact]
    public async Task MissingTokenRedirectsWithoutSendingRequest()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
        { ["BillingApi:BaseUrl"] = "https://api.test/api/" }).Build();
        var navigation = new Navigation();
        using var transport = new Transport();
        using var handler = new BillingAuthorizationHandler(new Tokens(false), navigation, config) { InnerHandler = transport };
        using var http = new HttpClient(handler);
        await Assert.ThrowsAsync<HttpRequestException>(() => http.GetAsync("https://api.test/api/session"));
        Assert.Equal(0, transport.Calls);
        Assert.Equal("authentication/login", navigation.Destination);
    }
}
