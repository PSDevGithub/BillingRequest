using System.Text.Json;
using System.Text.Json.Serialization;
using BillingRequest.Application;
using BillingRequest.Contracts;
using Microsoft.Extensions.Options;

namespace BillingRequest.Infrastructure;

public sealed class ReferenceDataSourceOptions
{
    public bool Enabled { get; set; }
    public int IntervalMinutes { get; set; } = 60;
    public string Provider { get; set; } = "Json";
    public string SnapshotPath { get; set; } = "";
    public BusinessCentralCredential Credential { get; set; } = new();
    public BusinessCentralCredential DocumentCredential { get; set; } = new();
    // Legacy offline tools can still read their DPAPI files. The API uses inline credentials.
    public string CredentialPath { get; set; } = "";
    public string DocumentCredentialPath { get; set; } = "";
    public string DocumentLegacyRoot { get; set; } = "";
    public string IntranetConnectionString { get; set; } = "";
    public string IntranetCredentialPath { get; set; } = "";
    public string Server { get; set; } = "syn-prodHu-ondemand.sql.azuresynapse.net";
    public string Database { get; set; } = "BCSync";
    public string IntranetServer { get; set; } = @"10.0.1.19\PSDEV1,15000";
    public string IntranetDatabase { get; set; } = "PS_Intranet_Latest";
    public string[] Companies { get; set; } = ["HU_PS"];
    public int CommandTimeoutSeconds { get; set; } = 300;
}

public sealed class JsonReferenceDataSource(IOptions<ReferenceDataSourceOptions> options) : IReferenceDataSource
{
    public async Task<ReferenceDataSnapshot> Fetch(CancellationToken ct)
    {
        var configured = options.Value.SnapshotPath;
        if (string.IsNullOrWhiteSpace(configured) || !Path.IsPathFullyQualified(configured)) throw new InvalidOperationException("A ReferenceDataSync:SnapshotPath abszolút útvonala nincs beállítva.");
        await using var stream = new FileStream(Path.GetFullPath(configured), FileMode.Open, FileAccess.Read, FileShare.Read);
        var json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        json.Converters.Add(new JsonStringEnumConverter());
        return await JsonSerializer.DeserializeAsync<ReferenceDataSnapshot>(stream, json, ct)
            ?? throw new InvalidOperationException("A törzsadat-pillanatkép üres.");
    }
}
