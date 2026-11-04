using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
namespace BillingRequest.Api.Browser;

// Tokens stay on the server. The browser only receives an encrypted authentication cookie with an opaque session id.
public sealed class ServerTokenVault(IMemoryCache cache, IHttpClientFactory clients, IOptionsMonitor<OpenIdConnectOptions> options, IConfiguration configuration, IDataProtectionProvider protection)
{
    private sealed class Entry
    {
        public string Access { get; set; } = "";
        public string? Refresh { get; set; }
        public string? IdToken { get; set; }
        public DateTimeOffset Expires { get; set; }
    }
    private readonly string? path = NormalizedPath(configuration["BrowserAuthentication:SessionStorePath"]);
    private readonly IDataProtector protector = protection.CreateProtector("BillingRequest.OidcTokens.v1");
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> gates = new();
    private static string? NormalizedPath(string? value) { if (string.IsNullOrWhiteSpace(value)) return null; var result = Path.GetFullPath(value); Directory.CreateDirectory(result); return result; }
    private static bool ValidSession(string session) => session.Length == 32 && session.All(Uri.IsHexDigit);
    private string FileName(string session) => Path.Combine(path!, session + ".token");
    private async Task<FileStream?> AcquireFileLock(string session)
    {
        if (path == null) return null;
        for (var attempt = 0; attempt < 100; attempt++)
        {
            try { return new FileStream(Path.Combine(path, session + ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) when (attempt < 99) { await Task.Delay(100); }
        }
        throw new HttpRequestException("A munkamenet átmenetileg zárolt.");
    }
    private Entry? Read(string session)
    {
        if (!ValidSession(session)) return null;
        if (path == null) return cache.TryGetValue<Entry>("token:" + session, out var cached) ? cached : null;
        try { return JsonSerializer.Deserialize<Entry>(protector.Unprotect(File.ReadAllBytes(FileName(session)))); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
        catch (System.Security.Cryptography.CryptographicException) { Remove(session); return null; }
        catch (JsonException) { Remove(session); return null; }
    }
    private void Write(string session, Entry entry)
    {
        if (path == null) { cache.Set("token:" + session, entry, TimeSpan.FromHours(8)); return; }
        var destination = FileName(session); var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllBytes(temporary, protector.Protect(JsonSerializer.SerializeToUtf8Bytes(entry)));
        File.Move(temporary, destination, true);
    }
    public void Store(string session, string access, string? refresh, DateTimeOffset expires, string? idToken = null) => Write(session, new Entry { Access = access, Refresh = refresh, IdToken = idToken, Expires = expires });
    public string? GetIdToken(string session) => Read(session)?.IdToken;
    public bool Contains(string session)
    {
        var entry = Read(session);
        return entry != null && (entry.Expires > DateTimeOffset.UtcNow.AddMinutes(1) || !string.IsNullOrEmpty(entry.Refresh));
    }
    public void Remove(string session)
    {
        if (!ValidSession(session)) return;
        if (path == null) cache.Remove("token:" + session);
        else try { File.Delete(FileName(session)); } catch (DirectoryNotFoundException) { }
    }
    public async Task<string> Get(string session)
    {
        var gate = gates.GetOrAdd(session, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();
        try
        {
            using var sharedLock = await AcquireFileLock(session);
            var entry = Read(session) ?? throw new HttpRequestException("A munkamenet lejárt. Jelentkezz be újra.");
            if (entry.Expires > DateTimeOffset.UtcNow.AddMinutes(1)) return entry.Access;
            if (string.IsNullOrEmpty(entry.Refresh)) throw new HttpRequestException("A hozzáférés lejárt. Jelentkezz be újra.");
            var oidc = options.Get("oidc");
            var metadata = oidc.Configuration ?? await oidc.ConfigurationManager!.GetConfigurationAsync(default);
            if (!Uri.TryCreate(metadata.TokenEndpoint, UriKind.Absolute, out var endpoint) || endpoint.Scheme != "https") throw new HttpRequestException("Érvénytelen tokenvégpont.");
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "refresh_token", ["refresh_token"] = entry.Refresh, ["client_id"] = oidc.ClientId!, ["client_secret"] = oidc.ClientSecret ?? "" }) };
            using var response = await clients.CreateClient("oidc-refresh").SendAsync(request);
            if (!response.IsSuccessStatusCode) { Remove(session); throw new HttpRequestException("A munkamenet nem újítható meg. Jelentkezz be újra."); }
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var access = json.RootElement.GetProperty("access_token").GetString();
            if (string.IsNullOrWhiteSpace(access)) throw new HttpRequestException("Hiányzó hozzáférési token.");
            entry.Access = access;
            if (json.RootElement.TryGetProperty("refresh_token", out var refresh)) entry.Refresh = refresh.GetString() ?? entry.Refresh;
            entry.Expires = DateTimeOffset.UtcNow.AddSeconds(json.RootElement.GetProperty("expires_in").GetInt32());
            Write(session, entry);
            return entry.Access;
        }
        finally { gate.Release(); }
    }
}
public sealed class BackendTokenProvider(IConfiguration configuration, IHttpContextAccessor context, ServerTokenVault vault)
{
    public async Task<string?> Get()
    {
        if (configuration["BrowserAuthentication:Mode"] != "Oidc") return null;
        var principal = context.HttpContext?.User;
        var session = principal?.Identity?.IsAuthenticated == true ? principal.FindFirstValue("br_session") : null;
        if (string.IsNullOrEmpty(session)) throw new HttpRequestException("Bejelentkezés szükséges.");
        return await vault.Get(session);
    }
}
