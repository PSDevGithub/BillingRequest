namespace BillingRequest.Api.Browser;

public sealed class ServerBearerHandler(BackendTokenProvider tokens) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            if (await tokens.Get() is { } token) request.Headers.Authorization = new("Bearer", token);
        }
        catch (HttpRequestException exception)
        {
            throw new HttpRequestException("A munkamenet lejárt. Jelentkezz be újra.", exception, System.Net.HttpStatusCode.Unauthorized);
        }
        return await base.SendAsync(request, cancellationToken);
    }
}
