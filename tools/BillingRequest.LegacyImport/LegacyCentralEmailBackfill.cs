using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BillingRequest.LegacyImport;

public sealed record LegacyCentralEmailBackfillResult(int SourceRows, int UpdatedInvoices, int UpdatedRuleBlueprints);

public static class LegacyCentralEmailBackfill
{
    public static async Task<LegacyCentralEmailBackfillResult> Run(string legacyConnection, DbContext target, CancellationToken ct = default)
    {
        var values = new DataTable();
        values.Columns.Add("InvoiceId", typeof(int));
        values.Columns.Add("SendEmailCentrally", typeof(bool));
        await using (var source = new SqlConnection(legacyConnection))
        {
            await source.OpenAsync(ct);
            await using var command = source.CreateCommand();
            command.CommandText = "SELECT ID, CONVERT(bit, ISNULL(SendEmailCentrally, 0)) FROM dbo.InvoiceHeader ORDER BY ID";
            command.CommandTimeout = 300;
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) values.Rows.Add(reader.GetInt32(0), reader.GetBoolean(1));
        }

        var connection = (SqlConnection)target.Database.GetDbConnection();
        var ownsConnection = connection.State != ConnectionState.Open;
        if (ownsConnection) await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        try
        {
            await using (var create = connection.CreateCommand())
            {
                create.Transaction = transaction;
                create.CommandText = "CREATE TABLE #CentralEmail(InvoiceId int NOT NULL PRIMARY KEY, SendEmailCentrally bit NOT NULL);";
                await create.ExecuteNonQueryAsync(ct);
            }
            using (var bulk = new SqlBulkCopy(connection, SqlBulkCopyOptions.CheckConstraints, transaction))
            {
                bulk.DestinationTableName = "#CentralEmail";
                bulk.ColumnMappings.Add("InvoiceId", "InvoiceId");
                bulk.ColumnMappings.Add("SendEmailCentrally", "SendEmailCentrally");
                await bulk.WriteToServerAsync(values, ct);
            }
            int invoices;
            await using (var update = connection.CreateCommand())
            {
                update.Transaction = transaction;
                update.CommandText = "UPDATE d SET SendEmailCentrally=s.SendEmailCentrally FROM dbo.InvoiceDetails d JOIN #CentralEmail s ON s.InvoiceId=d.InvoiceId WHERE d.SendEmailCentrally<>s.SendEmailCentrally;";
                invoices = await update.ExecuteNonQueryAsync(ct);
            }
            int rules;
            await using (var update = connection.CreateCommand())
            {
                update.Transaction = transaction;
                update.CommandText = "UPDATE d SET SendEmailCentrally=i.SendEmailCentrally FROM dbo.RuleInvoiceDetails d JOIN dbo.Rules r ON r.Id=d.RuleInputBillingRuleId JOIN dbo.InvoiceDetails i ON i.InvoiceId=r.TemplateInvoiceId WHERE d.SendEmailCentrally<>i.SendEmailCentrally;";
                rules = await update.ExecuteNonQueryAsync(ct);
            }
            await transaction.CommitAsync(ct);
            return new(values.Rows.Count, invoices, rules);
        }
        catch { await transaction.RollbackAsync(ct); throw; }
        finally { if (ownsConnection) await connection.CloseAsync(); }
    }
}
