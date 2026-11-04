

using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServerTokenVault = BillingRequest.Api.Browser.ServerTokenVault;

namespace BillingRequest.Tests;

public sealed class ServerTokenVaultTests
{
    [Fact] public async Task SharedStoreIsEncryptedAndReadableByAnotherInstance()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "br07-session-" + Guid.NewGuid().ToString("N"));
        var keys = Path.Combine(root, "keys"); var sessions = Path.Combine(root, "sessions");
        Directory.CreateDirectory(keys);
        try
        {
            ServiceProvider Instance()
            {
                var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["BrowserAuthentication:SessionStorePath"] = sessions }).Build();
                var services = new ServiceCollection();
                services.AddSingleton<IConfiguration>(config); services.AddMemoryCache(); services.AddHttpClient(); services.AddOptions();
                services.AddDataProtection().SetApplicationName("BillingRequest.Client.Tests").PersistKeysToFileSystem(new DirectoryInfo(keys));
                services.AddSingleton<ServerTokenVault>();
                return services.BuildServiceProvider();
            }
            using var first = Instance(); using var second = Instance();
            var session = Guid.NewGuid().ToString("N"); const string token = "secret-access-token-that-must-not-be-plaintext";
            const string idToken = "secret-id-token";
            first.GetRequiredService<ServerTokenVault>().Store(session, token, "refresh-secret", DateTimeOffset.UtcNow.AddMinutes(10), idToken);
            Assert.Equal(token, await second.GetRequiredService<ServerTokenVault>().Get(session));
            Assert.Equal(idToken, second.GetRequiredService<ServerTokenVault>().GetIdToken(session));
            var stored = await File.ReadAllBytesAsync(Assert.Single(Directory.GetFiles(sessions, "*.token")));
            Assert.DoesNotContain(token, Encoding.UTF8.GetString(stored), StringComparison.Ordinal);
            Assert.DoesNotContain(idToken, Encoding.UTF8.GetString(stored), StringComparison.Ordinal);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
