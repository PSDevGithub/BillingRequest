using Microsoft.Data.SqlClient;

namespace BillingRequest.LegacyImport;

public sealed record LegacySourceSummary(string Database, string SnapshotIsolationState, bool ReadCommittedSnapshot, IReadOnlyDictionary<string, long> Rows);
public sealed record LegacyValueCount(string Key, string Label, long Count);
public sealed record LegacySourceProfile(IReadOnlyList<LegacyValueCount> InvoiceStatuses, IReadOnlyList<LegacyValueCount> InvoiceSources, IReadOnlyList<LegacyValueCount> LineTypes, IReadOnlyList<LegacyValueCount> RuleStatuses, IReadOnlyList<LegacyValueCount> RuleFrequencies, IReadOnlyList<LegacyValueCount> AttachmentLocations);
public sealed record LegacySourceQuality(IReadOnlyDictionary<string, long> Checks);

public static class LegacySourceInspector
{
    private static readonly string[] RequiredTables =
    [
        "InvoiceHeader", "InvoiceBody", "InvoiceBodyAdminCost", "StatusHistory", "InvoiceAttachments",
        "tbl_RuleHeader", "tbl_RuleBody", "tbl_RuleStatusHistory", "tbl_SentBRFormsToClient"
    ];

    public static async Task<LegacySourceSummary> InspectAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var identity = connection.CreateCommand();
        identity.CommandText = "SELECT DB_NAME(), snapshot_isolation_state_desc, is_read_committed_snapshot_on FROM sys.databases WHERE name = DB_NAME()";
        await using var reader = await identity.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("A régi adatbázis azonossága nem ellenőrizhető.");
        var database = reader.GetString(0);
        var snapshot = reader.GetString(1);
        var readCommittedSnapshot = reader.GetBoolean(2);
        await reader.CloseAsync();
        if (!string.Equals(database, BillingRequest.Infrastructure.DatabaseTargets.LegacyDatabase, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Nem a jóváhagyott régi BillingRequest adatbázis nyílt meg.");

        var counts = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var table in RequiredTables)
        {
            await using var exists = connection.CreateCommand();
            exists.CommandText = "SELECT CASE WHEN OBJECT_ID(@name, 'U') IS NULL THEN 0 ELSE 1 END";
            exists.Parameters.AddWithValue("@name", "dbo." + table);
            if (Convert.ToInt32(await exists.ExecuteScalarAsync(cancellationToken)) != 1) throw new InvalidOperationException("Hiányzó kötelező forrástábla: " + table);
            await using var count = connection.CreateCommand();
            count.CommandText = table switch
            {
                "InvoiceHeader" => "SELECT COUNT_BIG(*) FROM dbo.InvoiceHeader",
                "InvoiceBody" => "SELECT COUNT_BIG(*) FROM dbo.InvoiceBody",
                "InvoiceBodyAdminCost" => "SELECT COUNT_BIG(*) FROM dbo.InvoiceBodyAdminCost",
                "StatusHistory" => "SELECT COUNT_BIG(*) FROM dbo.StatusHistory",
                "InvoiceAttachments" => "SELECT COUNT_BIG(*) FROM dbo.InvoiceAttachments",
                "tbl_RuleHeader" => "SELECT COUNT_BIG(*) FROM dbo.tbl_RuleHeader",
                "tbl_RuleBody" => "SELECT COUNT_BIG(*) FROM dbo.tbl_RuleBody",
                "tbl_RuleStatusHistory" => "SELECT COUNT_BIG(*) FROM dbo.tbl_RuleStatusHistory",
                "tbl_SentBRFormsToClient" => "SELECT COUNT_BIG(*) FROM dbo.tbl_SentBRFormsToClient",
                _ => throw new InvalidOperationException()
            };
            counts[table] = Convert.ToInt64(await count.ExecuteScalarAsync(cancellationToken));
        }
        return new(database, snapshot, readCommittedSnapshot, counts);
    }

    public static async Task<LegacySourceProfile> ProfileAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        async Task<IReadOnlyList<LegacyValueCount>> Query(string sql)
        {
            var rows = new List<LegacyValueCount>();
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) rows.Add(new(Convert.ToString(reader.GetValue(0)) ?? "", Convert.ToString(reader.GetValue(1)) ?? "", Convert.ToInt64(reader.GetValue(2))));
            return rows;
        }
        return new(
            await Query("SELECT CONVERT(nvarchar(30), s.ID_Status), s.Name, COUNT_BIG(h.ID) FROM dbo.Statuses s LEFT JOIN dbo.InvoiceHeader h ON h.ID_status=s.ID_Status GROUP BY s.ID_Status,s.Name ORDER BY s.ID_Status"),
            await Query("SELECT ISNULL(InvoiceSource,N'<NULL>'), ISNULL(InvoiceSource,N'<NULL>'), COUNT_BIG(*) FROM dbo.InvoiceHeader GROUP BY InvoiceSource ORDER BY InvoiceSource"),
            await Query("SELECT b.LineType,b.LineType,COUNT_BIG(*) FROM dbo.InvoiceBody AS b GROUP BY b.LineType ORDER BY b.LineType"),
            await Query("SELECT CONVERT(nvarchar(30),s.ID),s.Name,COUNT_BIG(h.ID) FROM dbo.tbl_RuleStatus s LEFT JOIN dbo.tbl_RuleStatusHistory h ON h.ID_RuleStatus=s.ID GROUP BY s.ID,s.Name ORDER BY s.ID"),
            await Query("SELECT CONVERT(nvarchar(30),f.ID),f.FrequencyName,COUNT_BIG(h.ID) FROM dbo.tbl_RuleFrequency f LEFT JOIN dbo.tbl_RuleHeader h ON h.ID_Frequency=f.ID GROUP BY f.ID,f.FrequencyName ORDER BY f.ID"),
            await Query("SELECT LocationKind,LocationKind,COUNT_BIG(*) FROM (SELECT CASE WHEN AttachmentURL LIKE 'http://%' OR AttachmentURL LIKE 'https://%' THEN 'http' WHEN AttachmentURL LIKE '\\\\%' THEN 'unc' WHEN AttachmentURL LIKE '[A-Za-z]:%' THEN 'drive' ELSE 'relative-or-other' END LocationKind FROM dbo.InvoiceAttachments WHERE OBSOLETE=0) q GROUP BY LocationKind")
        );
    }

    public static async Task<LegacySourceQuality> QualityAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        var checks = new Dictionary<string, long>();
        var queries = new Dictionary<string, string>
        {
            ["activeInvoiceDuplicateKeys"] = "SELECT COUNT_BIG(*) FROM (SELECT InvoiceSource,Customer_ID,Form_Name FROM dbo.InvoiceHeader WHERE ISNULL(OBSOLETE,0)=0 GROUP BY InvoiceSource,Customer_ID,Form_Name HAVING COUNT_BIG(*)>1) q",
            ["activeRuleDuplicateKeys"] = "SELECT COUNT_BIG(*) FROM (SELECT Invoince_Source,Name FROM dbo.tbl_RuleHeader WHERE OBSOLATE=0 GROUP BY Invoince_Source,Name HAVING COUNT_BIG(*)>1) q",
            ["invoicesWithoutLines"] = "SELECT COUNT_BIG(*) FROM dbo.InvoiceHeader h WHERE NOT EXISTS (SELECT 1 FROM dbo.InvoiceBody b WHERE b.[Inv_ Header ID]=h.ID)",
            ["orphanInvoiceLines"] = "SELECT COUNT_BIG(*) FROM dbo.InvoiceBody b WHERE NOT EXISTS (SELECT 1 FROM dbo.InvoiceHeader h WHERE h.ID=b.[Inv_ Header ID])",
            ["orphanStatusHistory"] = "SELECT COUNT_BIG(*) FROM dbo.StatusHistory s WHERE NOT EXISTS (SELECT 1 FROM dbo.InvoiceHeader h WHERE h.ID=s.ID_invoiceHeader)",
            ["unknownInvoiceStatus"] = "SELECT COUNT_BIG(*) FROM dbo.InvoiceHeader h WHERE NOT EXISTS (SELECT 1 FROM dbo.Statuses s WHERE s.ID_Status=h.ID_status)",
            ["unknownRuleTemplate"] = "SELECT COUNT_BIG(*) FROM dbo.tbl_RuleHeader r WHERE r.ID_InvoiceHeader IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.InvoiceHeader h WHERE h.ID=r.ID_InvoiceHeader)",
            ["activeAttachments"] = "SELECT COUNT_BIG(*) FROM dbo.InvoiceAttachments WHERE OBSOLETE=0",
            ["blankAttachmentUrls"] = "SELECT COUNT_BIG(*) FROM dbo.InvoiceAttachments WHERE OBSOLETE=0 AND NULLIF(LTRIM(RTRIM(AttachmentURL)),N'') IS NULL"
        };
        foreach (var pair in queries)
        {
            await using var command = connection.CreateCommand(); command.CommandText = pair.Value;
            checks[pair.Key] = Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
        }
        return new(checks);
    }
}
