using System.Data;
using System.Globalization;
using System.Net.Http.Json;
using BillingRequest.Application;
using BillingRequest.Contracts;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace BillingRequest.Infrastructure;

public sealed class BusinessCentralExternalOperationsSource(
    HttpClient http,
    IOptions<ReferenceDataSourceOptions> configured) : IExternalOperationsSource
{
    private static readonly HashSet<string> AllowedCompanies = ["HU_PS", "HU_AAPS", "HU_TSPS"];

    public async Task<ExternalOperationsSnapshot> Fetch(IReadOnlyList<ExternalLedgerCandidate> candidates, CancellationToken ct)
    {
        var options = configured.Value;
        Validate(options);
        var requested = candidates
            .Where(x => AllowedCompanies.Contains(x.Company) && !string.IsNullOrWhiteSpace(x.ExternalId))
            .Distinct()
            .ToArray();
        if (requested.Length == 0)
            return new("BusinessCentral/BCSync", DateTimeOffset.UtcNow, [], []);

        var credential = options.Credential.Resolve(options.CredentialPath, ResolvePath);
        var token = await AcquireToken(credential, ct);
        await using var connection = new SqlConnection(new SqlConnectionStringBuilder
        {
            DataSource = $"tcp:{options.Server},1433",
            InitialCatalog = options.Database,
            Encrypt = true,
            TrustServerCertificate = true,
            ConnectTimeout = options.CommandTimeoutSeconds,
            ApplicationIntent = ApplicationIntent.ReadOnly
        }.ConnectionString) { AccessToken = token };
        await connection.OpenAsync(ct);
        await AssertSource(connection, ct);

        var rows = new List<LedgerSourceRow>();
        foreach (var companyGroup in requested.GroupBy(x => x.Company, StringComparer.OrdinalIgnoreCase))
        {
            foreach (var batch in companyGroup.Select(x => x.ExternalId).Distinct(StringComparer.OrdinalIgnoreCase).Chunk(500))
                await ReadBatch(connection, companyGroup.Key, batch, options.CommandTimeoutSeconds, rows, ct);
        }

        var ledger = rows
            .GroupBy(x => new { x.Company, x.ExternalId, x.DocumentNumber })
            .Select(group => group.OrderByDescending(x => x.ModifiedAt).ThenByDescending(x => x.EntryNumber).First())
            .Select(x => new ExternalLedgerRow(
                $"bc-ledger/{x.Company}/{(string.IsNullOrWhiteSpace(x.SystemId) ? x.EntryNumber.ToString(CultureInfo.InvariantCulture) : x.SystemId)}",
                x.Company, x.ExternalId, x.DocumentNumber, ModifiedAt: x.ModifiedAt))
            .ToArray();
        return new("BusinessCentral/BCSync", DateTimeOffset.UtcNow, ledger, []);
    }

    internal static void Validate(ReferenceDataSourceOptions options)
    {
        if (!string.Equals(options.Server, BusinessCentralReferenceDataSource.AllowedServer, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(options.Database, BusinessCentralReferenceDataSource.AllowedDatabase, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("A Business Central ledgerforrás címe nincs engedélyezve.");
        if (options.Companies.Length == 0 || options.Companies.Any(x => !AllowedCompanies.Contains(x)))
            throw new InvalidOperationException("Ismeretlen Business Central cégprefix.");
        if (options.CommandTimeoutSeconds is < 10 or > 600)
            throw new InvalidOperationException("A Business Central ledger timeout értéke 10–600 másodperc lehet.");
        if (!options.Credential.HasValues && string.IsNullOrWhiteSpace(options.CredentialPath))
            throw new InvalidOperationException("A ReferenceDataSync:Credential nincs beállítva.");
    }

    private async Task<string> AcquireToken(ReferenceCredential credential, CancellationToken ct)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = credential.ClientId,
            ["client_secret"] = credential.ClientSecret,
            ["scope"] = "https://database.windows.net/.default",
            ["grant_type"] = "client_credentials"
        });
        using var response = await http.PostAsync($"https://login.microsoftonline.com/{Uri.EscapeDataString(credential.TenantId)}/oauth2/v2.0/token", content, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"A Business Central ledger tokenje nem kérhető le ({(int)response.StatusCode}).");
        var payload = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: ct);
        return !string.IsNullOrWhiteSpace(payload?.AccessToken)
            ? payload.AccessToken
            : throw new InvalidOperationException("A Business Central ledger tokenje üres.");
    }

    private static async Task AssertSource(SqlConnection connection, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT DB_NAME()";
        if (!string.Equals(Convert.ToString(await command.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture), BusinessCentralReferenceDataSource.AllowedDatabase, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Nem engedélyezett Business Central ledger-adatbázis.");
    }

    private static async Task ReadBatch(SqlConnection connection, string company, string[] externalIds, int timeout, List<LedgerSourceRow> target, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandTimeout = timeout;
        var parameters = externalIds.Select((_, index) => $"@external{index}").ToArray();
        command.CommandText = $"""
            SELECT RVLSystemId,RVLExternalDocumentNo,RVLDocumentNo,RVLSystemModifiedAt,RVLEntryNo
            FROM dbo.[{company}_CustomerLedgerEntries]
            WHERE RVLExternalDocumentNo IN ({string.Join(',', parameters)})
              AND RVLDocumentNo IS NOT NULL AND RVLDocumentNo <> N''
            """;
        for (var index = 0; index < externalIds.Length; index++)
            command.Parameters.Add(new SqlParameter(parameters[index], SqlDbType.NVarChar, 100) { Value = externalIds[index] });
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var externalId = Text(reader, 1);
            var documentNumber = Text(reader, 2);
            if (externalId.Length == 0 || documentNumber.Length == 0) continue;
            target.Add(new(company, Text(reader, 0), externalId, documentNumber, Offset(reader, 3), Number(reader, 4)));
        }
    }

    private static string Text(SqlDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? "" : Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture)?.Trim() ?? "";
    private static long Number(SqlDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? 0 : Convert.ToInt64(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
    private static DateTimeOffset? Offset(SqlDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal)) return null;
        var value = reader.GetValue(ordinal);
        if (value is DateTimeOffset offset) return offset;
        var date = Convert.ToDateTime(value, CultureInfo.InvariantCulture);
        return new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Utc));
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

    private sealed record LedgerSourceRow(string Company, string SystemId, string ExternalId, string DocumentNumber, DateTimeOffset? ModifiedAt, long EntryNumber);
    private sealed record TokenResponse([property: System.Text.Json.Serialization.JsonPropertyName("access_token")] string AccessToken);
}
