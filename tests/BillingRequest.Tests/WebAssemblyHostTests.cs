extern alias ClientApp;
using BillingRequest.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;


using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using BrowserBootstrap = BillingRequest.Contracts.BrowserBootstrap;
using ServerTokenVault = BillingRequest.Api.Browser.ServerTokenVault;

namespace BillingRequest.Tests;

public sealed class WebAssemblyHostTests
{
    private sealed class ExternalClientFilter : IStartupFilter
    {
        public Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> Configure(Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> next) => app =>
        {
            Microsoft.AspNetCore.Builder.UseExtensions.Use(app, (context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
                return nextMiddleware();
            });
            next(app);
        };
    }

    private sealed class BackendSubapplication : IStartupFilter
    {
        public Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> Configure(Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> next) => app =>
        {
            Microsoft.AspNetCore.Builder.UseExtensions.Use(app, (context, nextMiddleware) =>
            {
                context.Request.PathBase = "/ps_dev_team_solutions/BillingRequestServiceTest";
                return nextMiddleware();
            });
            next(app);
        };
    }
    private sealed class Backend(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return send(request);
        }
    }

    private sealed class HostFactory(bool oidc, Backend backend, bool bearer = false, string publicOrigin = "https://localhost/", bool externalClient = false) : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection connection = OpenConnection();
        private static SqliteConnection OpenConnection() { var value = new SqliteConnection("Data Source=:memory:"); value.Open(); return value; }
        protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) connection.Dispose(); }
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Generation:Enabled", "false");
            builder.UseSetting("ReferenceDataSync:Enabled", "false");
            builder.UseSetting("EmailDelivery:Enabled", "false");
            builder.UseSetting("Database:Provider", "Sqlite");
            builder.UseSetting("Authentication:Mode", bearer ? "Bearer" : "Local");
            builder.UseSetting("Authentication:Authority", "https://identity.invalid/");
            builder.UseSetting("Authentication:Audience", "billing-tests");
            builder.UseSetting("Authentication:Identity:DirectRoleClaim", "role");
            builder.UseSetting("BrowserAuthentication:PublicOrigin", publicOrigin);
            builder.UseSetting("BrowserAuthentication:Mode", oidc ? "Oidc" : "Local");
            builder.UseSetting("BrowserAuthentication:Authority", "https://identity.invalid/");
            builder.UseSetting("BrowserAuthentication:ClientId", "wasm-tests");
            builder.UseSetting("BrowserBackend:ApiBaseAddress", "https://backend.invalid/api/");
            builder.ConfigureServices(services =>
            {
                if (publicOrigin.Contains("/BillingRequestTest/", StringComparison.Ordinal)) services.AddTransient<IStartupFilter, BackendSubapplication>();
                if (externalClient) services.AddTransient<IStartupFilter, ExternalClientFilter>();
                services.AddSingleton<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(new Microsoft.AspNetCore.DataProtection.EphemeralDataProtectionProvider());
                services.RemoveAll<BillingDbContext>();
                services.RemoveAll<DbContextOptions<BillingDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<BillingDbContext>>();
                services.AddDbContext<BillingDbContext>(options => options.UseSqlite(connection));
                services.AddHttpClient("billing-backend").ConfigurePrimaryHttpMessageHandler(() => backend);
                if (oidc) services.PostConfigure<OpenIdConnectOptions>("oidc", options => options.ConfigurationManager = new Microsoft.IdentityModel.Protocols.StaticConfigurationManager<Microsoft.IdentityModel.Protocols.OpenIdConnect.OpenIdConnectConfiguration>(new()
                {
                    Issuer = "https://identity.invalid/",
                    AuthorizationEndpoint = "https://identity.invalid/authorize",
                    EndSessionEndpoint = "https://identity.invalid/logout"
                }));
            });
        }

        public HttpClient Browser() => CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

        public void SignIn(HttpClient client)
        {
            var session = Guid.NewGuid().ToString("N");
            Services.GetRequiredService<ServerTokenVault>().Store(session, "server-access-token", null, DateTimeOffset.UtcNow.AddHours(1), "server-id-token");
            var principal = new ClaimsPrincipal(new ClaimsIdentity([new("br_session", session), new(ClaimTypes.NameIdentifier, "test-user")], "Cookies"));
            var options = Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get("Cookies");
            var ticket = options.TicketDataFormat.Protect(new AuthenticationTicket(principal, new AuthenticationProperties(), "Cookies"));
            client.DefaultRequestHeaders.Add("Cookie", options.Cookie.Name + "=" + ticket);
        }
    }

    private static HttpResponseMessage Ok() => new(HttpStatusCode.OK) { Content = JsonContent.Create(new { ok = true }) };

    [Fact]
    public async Task ExternalClientCanReachHealthButStillNeedsApiAuthentication()
    {
        using var backend = new Backend(_ => Task.FromResult(Ok()));
        using var host = new HostFactory(false, backend, bearer: true, externalClient: true);
        using var browser = host.Browser();
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/session")).StatusCode);
    }

    [Theory]
    [InlineData("/login", "")]
    [InlineData("/downloads/invoices/157109/document?source=list", "downloads/invoices/157109/document?source=list")]
    public async Task SubapplicationLoginKeepsPublicCallbackReturnUrlAndCookiePaths(string route, string returnPath)
    {
        const string frontend = "https://inside2.test/BillingRequestTest/";
        using var backend = new Backend(_ => Task.FromResult(Ok()));
        using var host = new HostFactory(true, backend, publicOrigin: frontend);
        using var browser = host.Browser();
        using var response = await browser.GetAsync(route);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(response.Headers.Location!.Query);
        Assert.Equal(frontend + "signin-oidc", query["redirect_uri"]);
        var oidc = host.Services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get("oidc");
        var state = oidc.StateDataFormat.Unprotect(query["state"]!);
        Assert.Equal(frontend + returnPath, state!.RedirectUri);
        Assert.All(response.Headers.GetValues("Set-Cookie"), cookie => Assert.Contains("path=/BillingRequestTest/", cookie));
        var cookies = host.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get("Cookies");
        Assert.Equal("/BillingRequestTest/", cookies.Cookie.Path);
        Assert.Equal(".BillingRequest.Session", cookies.Cookie.Name);
        host.SignIn(browser);
        using var bootstrap = await browser.GetAsync("/bff/bootstrap");
        Assert.Equal(HttpStatusCode.OK, bootstrap.StatusCode);
        Assert.Contains(bootstrap.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith(".BillingRequest.Csrf=") && cookie.Contains("path=/BillingRequestTest/"));
        // The browser sends this path-scoped cookie to the frontend; the proxy passes it to the API.
        var csrfCookie = bootstrap.Headers.GetValues("Set-Cookie").Single(cookie => cookie.StartsWith(".BillingRequest.Csrf=")).Split(';')[0];
        var sessionCookie = string.Join("; ", browser.DefaultRequestHeaders.GetValues("Cookie"));
        browser.DefaultRequestHeaders.Remove("Cookie");
        browser.DefaultRequestHeaders.Add("Cookie", sessionCookie + "; " + csrfCookie);
        var token = (await bootstrap.Content.ReadFromJsonAsync<BrowserBootstrap>())!.AntiforgeryToken;
        using var logout = await browser.PostAsync("/logout", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        var logoutQuery = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(logout.Headers.Location!.Query);
        Assert.Equal(frontend, logoutQuery["post_logout_redirect_uri"]);
        Assert.Equal(frontend, oidc.StateDataFormat.Unprotect(logoutQuery["state"]!)!.RedirectUri);
    }

    [Fact]
    public async Task BrowserCookieCannotAuthenticateTheDirectBearerApi()
    {
        using var backend = new Backend(_ => Task.FromResult(Ok()));
        using var host = new HostFactory(true, backend, bearer: true);
        using var browser = host.Browser();
        host.SignIn(browser);
        Assert.Equal("Bearer", (await host.Services.GetRequiredService<IAuthenticationSchemeProvider>().GetDefaultAuthenticateSchemeAsync())!.Name);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/session")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/bff/api/session")).StatusCode);
    }

    [Theory]
    [InlineData("http://localhost:4200", HttpStatusCode.OK)]
    [InlineData("https://localhost", HttpStatusCode.OK)]
    [InlineData("https://untrusted.invalid", HttpStatusCode.Forbidden)]
    public async Task OnlyConfiguredOrLocalDevelopmentOriginsAreAccepted(string origin, HttpStatusCode expected)
    {
        using var backend = new Backend(_ => Task.FromResult(Ok()));
        using var host = new HostFactory(false, backend);
        using var browser = host.Browser();
        browser.DefaultRequestHeaders.Add("Origin", origin);
        Assert.Equal(expected, (await browser.GetAsync("/bff/bootstrap")).StatusCode);
    }

    [Fact]
    public async Task ApiDoesNotHostTheClientOrAServerCircuit()
    {
        using var backend = new Backend(_ => Task.FromResult(Ok()));
        using var host = new HostFactory(false, backend);
        using var browser = host.Browser();
        foreach (var path in new[] { "/", "/formeditor/form/157109", "/ruleeditor/rule/28935", "/appsettings.json" })
            Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.PostAsync("/_blazor/negotiate", null)).StatusCode);
        Assert.Equal(0, backend.Calls);
        Assert.DoesNotContain(typeof(ClientApp::BillingRequest.Client.Components.Routes).Assembly.GetReferencedAssemblies(),
            reference => reference.Name is "BillingRequest.Client" or "BillingRequest.Infrastructure" or "Microsoft.AspNetCore.Authentication.OpenIdConnect");
        Assert.DoesNotContain(typeof(Program).Assembly.GetReferencedAssemblies(),
            reference => reference.Name is "BillingRequest.Client" or "BillingRequest.Client.WebAssembly");
    }
    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task CookieBackedWritesRequireAntiforgeryAndPreserveBodyAndQuery(string method)
    {
        using var backend = new Backend(async request =>
        {
            Assert.Equal(method, request.Method.Method);
            Assert.Equal("https://backend.invalid/api/invoices/157109?version=4", request.RequestUri!.AbsoluteUri);
            Assert.Equal("{\"name\":\"WASM próba\"}", await request.Content!.ReadAsStringAsync());
            Assert.Equal("application/json", request.Content.Headers.ContentType!.MediaType);
            Assert.Null(request.Headers.Authorization);
            Assert.False(request.Headers.Contains("Cookie"));
            return Ok();
        });
        using var host = new HostFactory(false, backend);
        using var browser = host.Browser();
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.SendAsync(new(new HttpMethod(method), "/bff/api/invoices/157109?version=4"))).StatusCode);
        Assert.Equal(0, backend.Calls);
        var bootstrap = await browser.GetFromJsonAsync<BrowserBootstrap>("/bff/bootstrap");
        Assert.False(bootstrap!.OidcEnabled);
        using var request = new HttpRequestMessage(new HttpMethod(method), "/bff/api/invoices/157109?version=4")
        { Content = new StringContent("{\"name\":\"WASM próba\"}", System.Text.Encoding.UTF8, "application/json") };
        request.Headers.Add("X-BillingRequest-CSRF", bootstrap.AntiforgeryToken);
        request.Headers.Authorization = new("Bearer", "untrusted-browser-token");
        Assert.Equal(HttpStatusCode.OK, (await browser.SendAsync(request)).StatusCode);
        Assert.Equal(1, backend.Calls);
    }

    [Fact]
    public async Task OidcSessionStaysOnServerAndExpiredBrowserGets401InsteadOfHtml()
    {
        using var backend = new Backend(request =>
        {
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
            Assert.Equal("server-access-token", request.Headers.Authorization.Parameter);
            return Task.FromResult(Ok());
        });
        using var host = new HostFactory(true, backend);
        using var browser = host.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/bff/bootstrap")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/bff/api/session")).StatusCode);
        Assert.Equal(0, backend.Calls);
        host.SignIn(browser);
        var bootstrapResponse = await browser.GetAsync("/bff/bootstrap");
        var json = await bootstrapResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("server-access-token", json);
        Assert.DoesNotContain("server-id-token", json);
        Assert.True(bootstrapResponse.Headers.CacheControl!.NoStore);
        Assert.True((await bootstrapResponse.Content.ReadFromJsonAsync<BrowserBootstrap>())!.OidcEnabled);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/bff/api/session")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync("/logout", null)).StatusCode);
    }

    [Fact]
    public async Task DocumentNavigationChallengesAndValidLogoutRemovesTheServerSession()
    {
        using var backend = new Backend(_ => Task.FromResult(Ok()));
        using var host = new HostFactory(true, backend);
        using var browser = host.Browser();
        using var challenge = await browser.GetAsync("/login");
        Assert.True(challenge.StatusCode == HttpStatusCode.Redirect, await challenge.Content.ReadAsStringAsync());
        Assert.Equal("identity.invalid", challenge.Headers.Location!.Host);
        host.SignIn(browser);
        var bootstrap = await browser.GetFromJsonAsync<BrowserBootstrap>("/bff/bootstrap");
        using var logout = await browser.PostAsync("/logout", new FormUrlEncodedContent(new Dictionary<string, string>
        { ["__RequestVerificationToken"] = bootstrap!.AntiforgeryToken }));
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.Equal("/logout", logout.Headers.Location!.AbsolutePath);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/bff/bootstrap")).StatusCode);
        Assert.Equal(0, backend.Calls);
    }

    [Fact]
    public async Task ExistingPdfDownloadRouteWorksWithTheServerSideBearerToken()
    {
        using var backend = new Backend(request =>
        {
            Assert.Equal("https://backend.invalid/api/invoices/157109/document", request.RequestUri!.AbsoluteUri);
            Assert.Equal("server-access-token", request.Headers.Authorization!.Parameter);
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent("%PDF-1.7"u8.ToArray()) };
            response.Content.Headers.ContentType = new("application/pdf");
            response.Content.Headers.ContentDisposition = new("attachment") { FileNameStar = "invoice.pdf" };
            return Task.FromResult(response);
        });
        using var host = new HostFactory(true, backend);
        using var browser = host.Browser();
        host.SignIn(browser);
        using var response = await browser.GetAsync("/downloads/invoices/157109/document");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("%PDF-1.7", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task BinaryUploadsAndDownloadsKeepBytesAndFileHeaders()
    {
        byte[] bytes = [0, 1, 128, 255];
        using var backend = new Backend(async request =>
        {
            Assert.Equal(bytes, await request.Content!.ReadAsByteArrayAsync());
            var response = new HttpResponseMessage(HttpStatusCode.Created) { Content = new ByteArrayContent(bytes) };
            response.Content.Headers.ContentType = new("application/pdf");
            response.Content.Headers.ContentDisposition = new("attachment") { FileNameStar = "számla.pdf" };
            response.Headers.Add("Set-Cookie", "must-not-leak=1");
            return response;
        });
        using var host = new HostFactory(false, backend);
        using var browser = host.Browser();
        var bootstrap = await browser.GetFromJsonAsync<BrowserBootstrap>("/bff/bootstrap");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/bff/api/attachment-drafts?name=sz%C3%A1mla.pdf") { Content = new ByteArrayContent(bytes) };
        request.Content.Headers.ContentType = new("application/pdf");
        request.Headers.Add("X-BillingRequest-CSRF", bootstrap!.AntiforgeryToken);
        using var response = await browser.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(bytes, await response.Content.ReadAsByteArrayAsync());
        Assert.Equal("application/pdf", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("számla.pdf", response.Content.Headers.ContentDisposition!.FileNameStar);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task ApiValidationAndConflictResponsesReachTheBrowser()
    {
        using var backend = new Backend(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Conflict)
        { Content = JsonContent.Create(new { title = "Másik felhasználó módosította az igényt." }) }));
        using var host = new HostFactory(false, backend);
        using var browser = host.Browser();
        using var response = await browser.GetAsync("/bff/api/invoices/1");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("title", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("https://other.invalid")]
    [InlineData("%252e%252e/secrets")]
    [InlineData("invoices//1")]
    public async Task ProxyCannotBeUsedAsAnArbitraryUrl(string path)
    {
        using var backend = new Backend(_ => Task.FromResult(Ok()));
        using var host = new HostFactory(false, backend);
        using var browser = host.Browser();
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.GetAsync("/bff/api/" + path)).StatusCode);
        Assert.Equal(0, backend.Calls);
    }
}
