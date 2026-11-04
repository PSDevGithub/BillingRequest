using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
namespace BillingRequest.Api.Browser;

public static class ClientAuthentication
{
    public static bool AddBillingLogin(this WebApplicationBuilder builder)
    {
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<ServerTokenVault>();
        builder.Services.AddScoped<BackendTokenProvider>();
        builder.Services.AddHttpClient("oidc-refresh").ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        var enabled = builder.Configuration["BrowserAuthentication:Mode"] == "Oidc";
        if (!enabled)
        {
            if (!builder.Environment.IsDevelopment()) throw new InvalidOperationException("Helyi kliens csak Development környezetben indítható.");
            builder.Services.AddDataProtection().SetApplicationName("BillingRequest.Client")
                .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, ".local", "browser-keys")));
            builder.Services.AddAuthentication().AddCookie();
            builder.Services.AddAuthorization();
            return false;
        }
        var config = builder.Configuration.GetSection("BrowserAuthentication");
        if (!Uri.TryCreate(config["Authority"], UriKind.Absolute, out var authority) || authority.Scheme != "https" || string.IsNullOrWhiteSpace(config["ClientId"])) throw new InvalidOperationException("HTTPS OIDC Authority és ClientId szükséges.");
        var keyPath = config["SharedKeyPath"];
        var sessionPath = config["SessionStorePath"];
        var callbackPath = config["CallbackPath"] ?? "/signin-oidc";
        var publicOriginText = config["PublicOrigin"];
        var hasPublicOrigin = Uri.TryCreate(publicOriginText, UriKind.Absolute, out var publicOrigin)
            && (publicOrigin.Scheme == "https" || builder.Environment.IsDevelopment() && publicOrigin.IsLoopback);
        if (!callbackPath.StartsWith('/') || callbackPath.Contains("//", StringComparison.Ordinal)) throw new InvalidOperationException("Érvénytelen OIDC callback útvonal.");
        if (!builder.Environment.IsDevelopment() && (string.IsNullOrWhiteSpace(keyPath) || string.IsNullOrWhiteSpace(sessionPath) || !hasPublicOrigin))
            throw new InvalidOperationException("OIDC módban közös SharedKeyPath, SessionStorePath és HTTPS PublicOrigin szükséges.");
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            options.ForwardLimit = 1;
            foreach (var value in builder.Configuration.GetSection("Hosting:KnownProxies").Get<string[]>() ?? [])
                if (System.Net.IPAddress.TryParse(value, out var address)) options.KnownProxies.Add(address);
        });
        var protection = builder.Services.AddDataProtection().SetApplicationName("BillingRequest.Client");
        protection.PersistKeysToFileSystem(new DirectoryInfo(string.IsNullOrWhiteSpace(keyPath)
            ? Path.Combine(builder.Environment.ContentRootPath, ".local", "browser-keys") : Path.GetFullPath(keyPath)));
        builder.Services.AddAuthentication()
            .AddCookie("Cookies", options =>
            {
                options.Cookie.Name = ".BillingRequest.Session";
                options.Cookie.Path = BrowserAddress.CookiePath(builder.Configuration);
                options.Cookie.HttpOnly = true; options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.ExpireTimeSpan = TimeSpan.FromHours(8); options.SlidingExpiration = false;
                options.Events.OnValidatePrincipal = context =>
                {
                    var session = context.Principal?.FindFirstValue("br_session");
                    if (session == null || !context.HttpContext.RequestServices.GetRequiredService<ServerTokenVault>().Contains(session)) context.RejectPrincipal();
                    return Task.CompletedTask;
                };
            })
            .AddOpenIdConnect("oidc", options =>
            {
                options.SignInScheme = "Cookies"; options.SignOutScheme = "Cookies"; options.Authority = authority.AbsoluteUri; options.ClientId = config["ClientId"]; options.ClientSecret = config["ClientSecret"];
                options.ResponseType = config["ResponseType"] ?? "code"; options.UsePkce = options.ResponseType == "code"; options.SaveTokens = true; options.MapInboundClaims = false;
                options.CallbackPath = callbackPath;
                options.RequireHttpsMetadata = true; options.Scope.Add("offline_access");
                foreach (var scope in config.GetSection("Scopes").Get<string[]>() ?? []) options.Scope.Add(scope);
                if (!string.IsNullOrWhiteSpace(config["ApiScope"])) options.Scope.Add(config["ApiScope"]!);
                if (options.ResponseType.Contains("token", StringComparison.Ordinal)) options.Scope.Remove("offline_access");
                options.TokenValidationParameters.NameClaimType = "name"; options.TokenValidationParameters.RoleClaimType = "role";
                options.CorrelationCookie.SecurePolicy = options.NonceCookie.SecurePolicy = CookieSecurePolicy.Always;
                options.CorrelationCookie.Path = options.NonceCookie.Path = BrowserAddress.CookiePath(builder.Configuration);
                options.Events.OnRedirectToIdentityProvider = context =>
                {
                    if (hasPublicOrigin) context.ProtocolMessage.RedirectUri = Combine(publicOrigin!, callbackPath);
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToIdentityProviderForSignOut = context =>
                {
                    if (hasPublicOrigin) context.ProtocolMessage.PostLogoutRedirectUri = publicOrigin!.AbsoluteUri;
                    return Task.CompletedTask;
                };
                options.Events.OnTicketReceived = context =>
                {
                    var properties = context.Properties;
                    if (properties == null) { context.Fail("Az autentikációs munkamenet adatai hiányoznak."); return Task.CompletedTask; }
                    var access = properties.GetTokenValue("access_token");
                    var expires = properties.GetTokenValue("expires_at");
                    if (string.IsNullOrEmpty(access) || !DateTimeOffset.TryParse(expires, out var expiration)) { context.Fail("Az API-hozzáférési token hiányzik."); return Task.CompletedTask; }
                    var session = Guid.NewGuid().ToString("N");
                    context.HttpContext.RequestServices.GetRequiredService<ServerTokenVault>().Store(session, access, properties.GetTokenValue("refresh_token"), expiration, properties.GetTokenValue("id_token"));
                    ((ClaimsIdentity)context.Principal!.Identity!).AddClaim(new Claim("br_session", session));
                    properties.StoreTokens([]);
                    return Task.CompletedTask;
                };
            });
        
        return true;
    }
    private static string Combine(Uri origin, string path) => new Uri(origin.AbsoluteUri.TrimEnd('/') + "/" + path.TrimStart('/')).AbsoluteUri;
}
