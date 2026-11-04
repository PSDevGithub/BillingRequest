using Microsoft.AspNetCore.HttpOverrides;
namespace BillingRequest.Api;
public static class BrowserClients
{
    public static void AddBrowserClients(this WebApplicationBuilder builder)
    {
        var origins = builder.Configuration.GetSection("BrowserClients:AllowedOrigins").Get<string[]>() ?? [];
        builder.Services.AddCors(options => options.AddPolicy("BrowserClients", policy =>
            policy.WithOrigins(origins).AllowAnyMethod().AllowAnyHeader()
                .WithExposedHeaders("Content-Disposition", "X-BillingRequest-Auth-Error", "WWW-Authenticate")));
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            options.ForwardLimit = 1;
            foreach (var value in builder.Configuration.GetSection("Hosting:KnownProxies").Get<string[]>() ?? [])
                if (System.Net.IPAddress.TryParse(value, out var address)) options.KnownProxies.Add(address);
        });
    }
    public static bool AllowedOrigin(HttpContext context, IConfiguration configuration)
    {
        var origin = context.Request.Headers.Origin.ToString();
        return string.IsNullOrEmpty(origin) || (configuration.GetSection("BrowserClients:AllowedOrigins").Get<string[]>() ?? [])
            .Contains(origin, StringComparer.OrdinalIgnoreCase);
    }
}
