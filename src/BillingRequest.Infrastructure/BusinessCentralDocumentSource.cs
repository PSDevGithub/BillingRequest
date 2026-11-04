using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BillingRequest.Application;
using Microsoft.Extensions.Options;

namespace BillingRequest.Infrastructure;

public sealed class BusinessCentralDocumentSource(HttpClient http, IOptions<ReferenceDataSourceOptions> configured) : IInvoiceDocumentSource
{
    private const string Account = "pshudsbusinesscentral001";
    private static readonly HashSet<string> Companies = ["HU_PS", "HU_AAPS", "HU_TSPS"];
    private string? accessToken;
    private DateTimeOffset accessTokenExpiresAt;

    public async Task<InvoiceDocument?> Fetch(string company, string documentNumber, CancellationToken ct)
    {
        if (!Companies.Contains(company) || string.IsNullOrWhiteSpace(documentNumber) || documentNumber.Length > 100 || documentNumber.Any(char.IsControl))
            return null;
        var options = configured.Value;
        if (string.IsNullOrWhiteSpace(options.DocumentCredentialPath)) throw new InvalidOperationException("A ReferenceDataSync:DocumentCredentialPath nincs beállítva.");
        var credential = ProtectedReferenceCredential.Read(ResolvePath(options.DocumentCredentialPath));
        var token = await AcquireToken(credential, ct);
        var companyFolder = company[3..] + "HU";
        var fileName = documentNumber.Replace('/', '_').Replace('\\', '_') + ".pdf";
        var url = $"https://{Account}.dfs.core.windows.net/finance/{Uri.EscapeDataString(companyFolder)}/{Uri.EscapeDataString(fileName)}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.TryAddWithoutValidation("x-ms-version", "2023-11-03");
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return await FetchLegacy(options.DocumentLegacyRoot, company, fileName, ct);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"A Business Central bizonylat nem olvasható ({(int)response.StatusCode}).");
        const int limit = 25 * 1024 * 1024;
        if (response.Content.Headers.ContentLength is > limit) throw new InvalidOperationException("A bizonylat PDF túllépi a 25 MB-os korlátot.");
        await using var source = await response.Content.ReadAsStreamAsync(ct);
        using var target = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await source.ReadAsync(buffer, ct)) > 0)
        {
            if (target.Length + read > limit) throw new InvalidOperationException("A bizonylat PDF túllépi a 25 MB-os korlátot.");
            await target.WriteAsync(buffer.AsMemory(0, read), ct);
        }
        var content = target.ToArray();
        if (content.Length < 5 || !content.AsSpan(0, 5).SequenceEqual("%PDF-"u8)) throw new InvalidOperationException("A Business Central dokumentum nem érvényes PDF.");
        return new(fileName, "application/pdf", content);
    }

    private static async Task<InvoiceDocument?> FetchLegacy(string configuredRoot, string company, string fileName, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(configuredRoot) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
        var companyFolder = company == "HU_PS" ? "Process Solutions" : company[3..];
        var root = Path.GetFullPath(configuredRoot);
        var companyRoot = Path.GetFullPath(Path.Combine(root, companyFolder));
        if (!companyRoot.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return null;
        var path = Path.GetFullPath(Path.Combine(companyRoot, fileName));
        if (!path.StartsWith(companyRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return null;
        const int limit = 25 * 1024 * 1024;
        var info = new FileInfo(path);
        if (info.Length > limit) throw new InvalidOperationException("A bizonylat PDF túllépi a 25 MB-os korlátot.");
        var content = await File.ReadAllBytesAsync(path, ct);
        if (content.Length > limit) throw new InvalidOperationException("A bizonylat PDF túllépi a 25 MB-os korlátot.");
        if (content.Length < 5 || !content.AsSpan(0, 5).SequenceEqual("%PDF-"u8)) throw new InvalidOperationException("A történeti dokumentum nem érvényes PDF.");
        return new(fileName, "application/pdf", content);
    }

    private async Task<string> AcquireToken(ReferenceCredential credential, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(accessToken) && accessTokenExpiresAt > DateTimeOffset.UtcNow.AddMinutes(1)) return accessToken;
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = credential.ClientId, ["client_secret"] = credential.ClientSecret,
            ["scope"] = "https://storage.azure.com/.default", ["grant_type"] = "client_credentials"
        });
        using var response = await http.PostAsync($"https://login.microsoftonline.com/{Uri.EscapeDataString(credential.TenantId)}/oauth2/v2.0/token", content, ct);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"A Business Central dokumentumtoken nem kérhető le ({(int)response.StatusCode}).");
        var payload = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: ct);
        if (string.IsNullOrWhiteSpace(payload?.AccessToken)) throw new InvalidOperationException("A Business Central dokumentumtoken üres.");
        accessToken = payload.AccessToken;
        accessTokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(payload.ExpiresIn, 120));
        return accessToken;
    }

    private static string ResolvePath(string path)
    {
        if (Path.IsPathFullyQualified(path)) return path;
        foreach (var start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BillingRequest.sln"))) directory = directory.Parent;
            if (directory is not null) return Path.GetFullPath(path, directory.FullName);
        }
        return Path.GetFullPath(path, AppContext.BaseDirectory);
    }

    private sealed record TokenResponse(
        [property: System.Text.Json.Serialization.JsonPropertyName("access_token")] string AccessToken,
        [property: System.Text.Json.Serialization.JsonPropertyName("expires_in")] int ExpiresIn);
}
