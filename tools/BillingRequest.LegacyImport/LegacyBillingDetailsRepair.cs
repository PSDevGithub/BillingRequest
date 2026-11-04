using BillingRequest.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BillingRequest.LegacyImport;

public sealed record LegacyBillingDetailsRepairResult(int Compared, int InvoiceDatesUpdated, int PaymentTermCodesUpdated);

public static class LegacyBillingDetailsRepair
{
    private sealed record SourceRow(DateOnly InvoiceDate, string PaymentTermCode);
    private sealed record TargetRow(int Id, string LegacyId, DateOnly InvoiceDate, string PaymentTermCode);

    public static async Task<LegacyBillingDetailsRepairResult> Run(
        string legacyConnectionString,
        SqlServerBillingDbContext target,
        CancellationToken cancellationToken = default)
    {
        var source = await ReadSource(legacyConnectionString, cancellationToken);
        var targetRows = await (
            from mapping in target.LegacyImportMappings.AsNoTracking()
            join invoice in target.Invoices.AsNoTracking() on mapping.TargetLegacyId equals (int?)invoice.Id
            where mapping.EntityType == "invoice" && mapping.TargetLegacyId != null
            select new TargetRow(invoice.Id, mapping.LegacyId, invoice.Data.InvoiceDate, invoice.Data.PaymentTermCode))
            .ToListAsync(cancellationToken);

        var dateIds = new HashSet<int>();
        var paymentIds = new HashSet<int>();
        foreach (var row in targetRows)
        {
            if (!int.TryParse(row.LegacyId, out var legacyId) || !source.TryGetValue(legacyId, out var expected)) continue;
            if (row.InvoiceDate != expected.InvoiceDate) dateIds.Add(row.Id);
            if (!string.Equals(row.PaymentTermCode, expected.PaymentTermCode, StringComparison.Ordinal)) paymentIds.Add(row.Id);
        }

        var changedIds = dateIds.Concat(paymentIds).Distinct().ToArray();
        var legacyIdsByTarget = targetRows.ToDictionary(x => x.Id, x => x.LegacyId);
        await using var transaction = await target.Database.BeginTransactionAsync(cancellationToken);
        foreach (var batch in changedIds.Chunk(1000))
        {
            var invoices = await target.Invoices.Where(x => batch.Contains(x.Id)).ToListAsync(cancellationToken);
            foreach (var invoice in invoices)
            {
                var legacyId = legacyIdsByTarget[invoice.Id];
                var expected = source[int.Parse(legacyId)];
                if (dateIds.Contains(invoice.Id))
                {
                    invoice.Data.InvoiceDate = expected.InvoiceDate;
                    invoice.InvoiceDate = expected.InvoiceDate;
                }
                if (paymentIds.Contains(invoice.Id)) invoice.Data.PaymentTermCode = expected.PaymentTermCode;
            }
            await target.SaveChangesAsync(cancellationToken);
            target.ChangeTracker.Clear();
        }
        await transaction.CommitAsync(cancellationToken);
        return new(targetRows.Count, dateIds.Count, paymentIds.Count);
    }

    private static async Task<Dictionary<int, SourceRow>> ReadSource(string connectionString, CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, SourceRow>();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        if (!string.Equals(connection.Database, DatabaseTargets.LegacyDatabase, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("A forrás nem a csak olvasható régi BillingRequest adatbázis.");
        await using var command = connection.CreateCommand();
        command.CommandTimeout = 300;
        command.CommandText = "SELECT ID,Invoice_Date,Due_Date,[Payment Term] FROM dbo.InvoiceHeader ORDER BY ID";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var id = reader.GetInt32(0);
            var invoiceDate = DateOnly.FromDateTime(reader.GetDateTime(1));
            var dueDate = reader.IsDBNull(2) ? invoiceDate : DateOnly.FromDateTime(reader.GetDateTime(2));
            var days = Math.Clamp(dueDate.DayNumber - invoiceDate.DayNumber, 0, 365);
            var code = reader.IsDBNull(3) ? "" : reader.GetString(3).Trim();
            result[id] = new(invoiceDate, string.IsNullOrWhiteSpace(code) ? $"{days}DAY" : code);
        }
        return result;
    }
}
