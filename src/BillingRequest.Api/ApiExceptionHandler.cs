using BillingRequest.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
namespace BillingRequest.Api;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var business = exception as BusinessException;
        var status = business?.StatusCode ?? 500;
        if (business == null) logger.LogError(exception, "Unhandled request error {TraceId}", context.TraceIdentifier);
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Title = business?.Message ?? "Váratlan hiba történt.", Extensions = { ["traceId"] = context.TraceIdentifier } }, cancellationToken);
        return true;
    }
}
