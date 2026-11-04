using Microsoft.AspNetCore.Authentication;
using BillingRequest.Contracts;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Features;

namespace BillingRequest.Api.Browser;

public static class BrowserBackend
{
    public static void MapBrowserBackend(this WebApplication app, bool oidcEnabled)
    {
        var group = app.MapGroup("/bff").AllowAnonymous();
        // Return an API status, not an HTML OIDC redirect to fetch(). The document/login routes still challenge.
        group.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            if (oidcEnabled && !await AuthenticateBrowser(context.HttpContext))
                return Results.Problem("Bejelentkezés szükséges.", statusCode: 401);
            return await next(context);
        });
        group.MapGet("/bootstrap", (HttpContext context, IAntiforgery antiforgery) =>
            new BrowserBootstrap(oidcEnabled, antiforgery.GetAndStoreTokens(context).RequestToken!));

        group.MapMethods("/api/{**path}", ["GET", "HEAD", "POST", "PUT", "PATCH", "DELETE"], Forward);
        var downloads = app.MapGroup("/downloads").AllowAnonymous();
        downloads.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            if (oidcEnabled && !await AuthenticateBrowser(context.HttpContext))
                return Results.Challenge(new AuthenticationProperties { RedirectUri = BrowserAddress.PublicUrl(app.Configuration, context.HttpContext.Request.Path + context.HttpContext.Request.QueryString) }, ["oidc"]);
            return await next(context);
        });
        downloads.MapGet("/attachments/{id:guid}", (Guid id, HttpContext context, IAntiforgery csrf, IHttpClientFactory clients) => Forward(context, $"attachments/{id}", csrf, clients));
        downloads.MapGet("/invoices/{id:int}/document", (int id, HttpContext context, IAntiforgery csrf, IHttpClientFactory clients) => Forward(context, $"invoices/{id}/document", csrf, clients));
        downloads.MapMethods("/exports/{id:guid}", ["GET", "HEAD"], (Guid id, HttpContext context, IAntiforgery csrf, IHttpClientFactory clients) => Forward(context, $"exports/{id}", csrf, clients));
        downloads.MapGet("/dispatch/{id:guid}", (Guid id, HttpContext context, IAntiforgery csrf, IHttpClientFactory clients) => Forward(context, $"dispatch/{id}/message", csrf, clients));
        downloads.MapGet("/reports.xlsx", (HttpContext context, IAntiforgery csrf, IHttpClientFactory clients) => Forward(context, "reports.xlsx", csrf, clients));
    }

    public static async Task<bool> AuthenticateBrowser(HttpContext context)
    {
        var result = await context.AuthenticateAsync("Cookies");
        if (!result.Succeeded || result.Principal == null) return false;
        context.User = result.Principal;
        return true;
    }

    private static async Task Forward(HttpContext context, string? path, IAntiforgery antiforgery, IHttpClientFactory clients)
    {
        if (!ValidPath(path)) { context.Response.StatusCode = 400; return; }
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            try { await antiforgery.ValidateRequestAsync(context); }
            catch (AntiforgeryValidationException)
            {
                await Results.Problem("A munkamenet ellenőrzése sikertelen. Töltsd újra az oldalt.", statusCode: 400).ExecuteAsync(context);
                return;
            }
        }
        using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), path + context.Request.QueryString);
        if (context.Features.Get<IHttpRequestBodyDetectionFeature>()?.CanHaveBody == true)
        {
            request.Content = new StreamContent(context.Request.Body);
            if (context.Request.ContentType is { } contentType) request.Content.Headers.TryAddWithoutValidation("Content-Type", contentType);
        }
        try
        {
            using var response = await clients.CreateClient("billing-backend").SendAsync(request, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
            context.Response.StatusCode = (int)response.StatusCode;
            // Explicit allowlist: never relay Set-Cookie, redirects, or transport headers from the API.
            foreach (var name in new[] { "Content-Type", "Content-Disposition", "Content-Length" })
                if (response.Content.Headers.TryGetValues(name, out var values)) context.Response.Headers[name] = values.ToArray();
            foreach (var name in new[] { "WWW-Authenticate", "X-BillingRequest-Auth-Error" })
                if (response.Headers.TryGetValues(name, out var values)) context.Response.Headers[name] = values.ToArray();
            if (!HttpMethods.IsHead(context.Request.Method))
                await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        }
        catch (HttpRequestException exception) when (exception.StatusCode == System.Net.HttpStatusCode.Unauthorized && !context.Response.HasStarted)
        {
            context.Response.Headers.Remove("Content-Length");
            await Results.Problem("A munkamenet lejárt. Jelentkezz be újra.", statusCode: 401).ExecuteAsync(context);
        }
        catch (HttpRequestException) when (!context.Response.HasStarted)
        {
            context.Response.Headers.Remove("Content-Length");
            await Results.Problem("A szolgáltatás átmenetileg nem érhető el. Próbáld újra.", statusCode: 502).ExecuteAsync(context);
        }
        catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested && !context.Response.HasStarted)
        {
            context.Response.Headers.Remove("Content-Length");
            await Results.Problem("A szolgáltatás nem válaszolt időben.", statusCode: 504).ExecuteAsync(context);
        }
    }

    private static bool ValidPath(string? path) => !string.IsNullOrWhiteSpace(path)
        && !path.StartsWith('/') && !path.Contains('\\') && !path.Contains(':')
        && !path.Contains('%') && !path.Contains('?') && !path.Contains('#')
        && path.Split('/').All(segment => segment.Length > 0 && segment is not "." and not "..");
}
