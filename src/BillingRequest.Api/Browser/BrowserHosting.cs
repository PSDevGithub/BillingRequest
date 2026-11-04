using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;

namespace BillingRequest.Api.Browser;

public static class BrowserHosting
{
    public static bool AddBrowserHosting(this WebApplicationBuilder builder)
    {
        var oidc = builder.AddBillingLogin();
        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-BillingRequest-CSRF";
            options.Cookie.Name = ".BillingRequest.Csrf";
            options.Cookie.Path = BrowserAddress.CookiePath(builder.Configuration);
        });
        builder.Services.AddTransient<ServerBearerHandler>();
        // The browser never receives an access/refresh token. Reuse the normal JWT API pipeline,
        // including legacy profile/role resolution and audit, via this internal connection.
        builder.Services.AddHttpClient("billing-backend", client => client.BaseAddress = new Uri(
            builder.Configuration["BrowserBackend:ApiBaseAddress"] ?? "http://localhost:5180/api/"))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            .AddHttpMessageHandler<ServerBearerHandler>();
        return oidc;
    }

    public static void MapBrowserLogin(this WebApplication app, bool oidc)
    {
        if (!oidc) return;
        app.MapGet("/login", () => Results.Challenge(new AuthenticationProperties { RedirectUri = BrowserAddress.PublicUrl(app.Configuration) }, ["oidc"])).AllowAnonymous();
        app.MapPost("/logout", async (HttpContext context, IAntiforgery antiforgery, ServerTokenVault vault) =>
        {
            if (!await BrowserBackend.AuthenticateBrowser(context)) return Results.Unauthorized();
            try { await antiforgery.ValidateRequestAsync(context); }
            catch (AntiforgeryValidationException) { return Results.BadRequest("Érvénytelen kijelentkezési kérés."); }
            var session = context.User.FindFirst("br_session")?.Value;
            var properties = new AuthenticationProperties { RedirectUri = BrowserAddress.PublicUrl(app.Configuration) };
            if (session != null)
            {
                var idToken = vault.GetIdToken(session);
                if (!string.IsNullOrWhiteSpace(idToken)) properties.StoreTokens([new AuthenticationToken { Name = "id_token", Value = idToken }]);
                vault.Remove(session);
            }
            return Results.SignOut(properties, ["Cookies", "oidc"]);
        }).AllowAnonymous();
    }

    public static bool AllowedOrigin(HttpContext context, IConfiguration config, bool development)
    {
        var origin = context.Request.Headers.Origin.ToString();
        if (string.IsNullOrEmpty(origin)) return true;
        // OIDC form_post callbacks carry the identity provider's origin; the OIDC middleware
        // validates state, correlation and nonce. They must not be treated as API writes.
        if (context.Request.Path == (config["BrowserAuthentication:CallbackPath"] ?? "/signin-oidc")) return true;
        if (Uri.TryCreate(config["BrowserAuthentication:PublicOrigin"], UriKind.Absolute, out var publicOrigin)
            && string.Equals(origin, publicOrigin.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase)) return true;
        return development && origin is "http://localhost:4200" or "http://localhost:5181" or "http://localhost:5180";
    }
}
