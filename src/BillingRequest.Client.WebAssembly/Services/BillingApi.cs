using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using BillingRequest.Contracts;
namespace BillingRequest.Client.Services;

public sealed class BillingApi(HttpClient http)
{
    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        try
        {
            return await http.SendAsync(request);
        }
        catch (TaskCanceledException exception)
        {
            throw new HttpRequestException("A szolgáltatás nem válaszolt időben.", exception, System.Net.HttpStatusCode.RequestTimeout);
        }
    }
    public async Task<T> Get<T>(string path) => await Read<T>(await Send(HttpMethod.Get, path));
    public async Task<T> Post<T>(string path, object input) => await Read<T>(await Send(HttpMethod.Post, path, JsonContent.Create(input)));
    public async Task<T> Put<T>(string path, object input) => await Read<T>(await Send(HttpMethod.Put, path, JsonContent.Create(input)));
    public async Task Post(string path, object input) { using var response = await Send(HttpMethod.Post, path, JsonContent.Create(input)); await Check(response); }
    public async Task Delete(string path) { using var response = await Send(HttpMethod.Delete, path); await Check(response); }
    public async Task<(byte[] Content, string ContentType, string Name)> File(string path) {
        using var response = await Send(HttpMethod.Get, path); await Check(response);
        return (await response.Content.ReadAsByteArrayAsync(), response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream", response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "download");
    }
    public async Task Upload(int invoiceId, long version, string name, byte[] bytes) {
        using var content = new ByteArrayContent(bytes); content.Headers.ContentType = new("application/octet-stream");
        using var response = await Send(HttpMethod.Post, $"invoices/{invoiceId}/attachments?version={version}&name={Uri.EscapeDataString(name)}", content); await Check(response);
    }
    public async Task<AttachmentDraftDto> StageUpload(Guid setId, string name, string contentType, byte[] bytes) {
        using var content = new ByteArrayContent(bytes); content.Headers.ContentType = new(string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        return await Read<AttachmentDraftDto>(await Send(HttpMethod.Post, $"attachment-drafts?setId={setId}&name={Uri.EscapeDataString(name)}", content));
    }
    private static async Task<T> Read<T>(HttpResponseMessage response)
    {
        using (response)
        {
            await Check(response);
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return default!;
            try
            {
                return await response.Content.ReadFromJsonAsync<T>()
                    ?? throw new HttpRequestException("A szolgáltatás üres választ adott.");
            }
            catch (JsonException exception)
            {
                throw new HttpRequestException("A szolgáltatás érvénytelen választ adott.", exception);
            }
            catch (NotSupportedException exception)
            {
                throw new HttpRequestException("A szolgáltatás válaszformátuma nem támogatott.", exception);
            }
        }
    }
    private static async Task Check(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        var text = await response.Content.ReadAsStringAsync();
        string? title = null;
        try { using var doc = JsonDocument.Parse(text); if (doc.RootElement.TryGetProperty("title", out var value)) title = value.GetString(); } catch (JsonException) { }
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            title ??= response.Headers.TryGetValues("X-BillingRequest-Auth-Error", out var details) ? details.FirstOrDefault() : null;
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            title ??= AuthenticationError(response.Headers.WwwAuthenticate) ?? "A bejelentkezési token érvénytelen vagy lejárt. Jelentkezz be újra.";
        throw new HttpRequestException(title ?? $"A szolgáltatás hibát jelzett ({(int)response.StatusCode}).", null, response.StatusCode);
    }
    private static string? AuthenticationError(HttpHeaderValueCollection<AuthenticationHeaderValue> values)
    {
        foreach (var value in values)
        {
            var parameter = value.Parameter;
            if (string.IsNullOrWhiteSpace(parameter)) continue;
            const string marker = "error_description=";
            var start = parameter.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (start < 0) continue;
            var description = parameter[(start + marker.Length)..].Trim();
            if (description.StartsWith('"')) description = description[1..];
            var end = description.IndexOf('"');
            if (end >= 0) description = description[..end];
            if (!string.IsNullOrWhiteSpace(description)) return description.Replace("\\\"", "\"");
        }
        return null;
    }
    public static string Status(RequestStatus value) => value switch
    {
        RequestStatus.Created => "Created", RequestStatus.Approved => "Approved", RequestStatus.Submitted => "Submitted",
        RequestStatus.Exported => "Exported", RequestStatus.Completed => "Completed", RequestStatus.NotInvoiced => "Not Invoiced", RequestStatus.Reverted => "Reverted", _ => value.ToString()
    };
}
