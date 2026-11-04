using System.Text.Json;
using BillingRequest.Application;
using BillingRequest.Contracts;
using Microsoft.Extensions.Options;

namespace BillingRequest.Infrastructure;

public sealed class ExternalOperationsOptions
{
    public string Provider { get; set; } = "Json";
    public string SnapshotPath { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 30;
}

public sealed class JsonExternalOperationsSource(IOptions<ExternalOperationsOptions> options) : IExternalOperationsSource
{
    public async Task<ExternalOperationsSnapshot> Fetch(IReadOnlyList<ExternalLedgerCandidate> candidates, CancellationToken ct)
    {
        var configured = options.Value.SnapshotPath;
        if (string.IsNullOrWhiteSpace(configured) || !Path.IsPathFullyQualified(configured))
            throw new InvalidOperationException("Az ExternalOperations:SnapshotPath abszolút útvonala nincs beállítva.");
        await using var stream = new FileStream(Path.GetFullPath(configured), FileMode.Open, FileAccess.Read, FileShare.Read);
        return await JsonSerializer.DeserializeAsync<ExternalOperationsSnapshot>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, ct)
            ?? throw new InvalidOperationException("A külső műveleti pillanatkép üres.");
    }
}
