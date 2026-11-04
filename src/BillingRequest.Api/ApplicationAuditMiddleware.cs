using System.Diagnostics;
using System.Security.Claims;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;

namespace BillingRequest.Api;

public sealed class ApplicationAuditMiddleware(RequestDelegate next, IServiceScopeFactory scopes, TimeProvider clock, ILogger<ApplicationAuditMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api")) { await next(context); return; }
        var timer = Stopwatch.StartNew();
        try { await next(context); }
        finally
        {
            timer.Stop();
            if (context.User.Identity?.IsAuthenticated == true)
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
                    var (action, targetType, targetId) = Describe(context);
                    db.ApplicationAuditLogs.Add(new ApplicationAuditLog
                    {
                        At = clock.GetUtcNow(),
                        Actor = context.User.FindFirstValue(BillingClaims.Subject) ?? "unknown",
                        ActorName = context.User.FindFirstValue(BillingClaims.DisplayName) ?? "unknown",
                        Method = context.Request.Method,
                        Path = context.Request.Path.Value ?? "",
                        Action = action,
                        TargetType = targetType,
                        TargetId = targetId,
                        StatusCode = context.Response.StatusCode,
                        DurationMs = timer.ElapsedMilliseconds
                    });
                    await db.SaveChangesAsync(CancellationToken.None);
                }
                catch (Exception exception) { logger.LogError(exception, "Az alkalmazás auditbejegyzése nem menthető."); }
            }
        }
    }

    private static (string Action, string TargetType, string TargetId) Describe(HttpContext context)
    {
        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? "";
        var values = context.Request.RouteValues;
        var id = Convert.ToString(values.GetValueOrDefault("id") ?? values.GetValueOrDefault("number") ?? values.GetValueOrDefault("subject")) ?? "";
        if (path.Contains("/invoices/", StringComparison.OrdinalIgnoreCase)) return (method == "GET" ? "FormOpened" : "FormChanged", "Form", id);
        if (path.EndsWith("/invoices", StringComparison.OrdinalIgnoreCase)) return (method == "GET" ? "FormListViewed" : "FormCreated", "Form", id);
        if (path.Contains("/rules/", StringComparison.OrdinalIgnoreCase)) return (method == "GET" ? "RuleOpened" : "RuleChanged", "Rule", id);
        if (path.EndsWith("/rules", StringComparison.OrdinalIgnoreCase)) return (method == "GET" ? "RuleListViewed" : "RuleCreated", "Rule", id);
        if (path.Contains("/developer/users", StringComparison.OrdinalIgnoreCase)) return (method == "GET" ? "UserListViewed" : "UserChanged", "User", id);
        if (path.Contains("/generation-runs", StringComparison.OrdinalIgnoreCase)) return ("GenerationRunsViewed", "Generation", id);
        if (path.Contains("/audit-log", StringComparison.OrdinalIgnoreCase)) return ("AuditLogViewed", "Audit", id);
        return ($"{method} {path}", "", id);
    }
}
