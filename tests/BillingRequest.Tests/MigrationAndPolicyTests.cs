using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace BillingRequest.Tests;

public sealed class MigrationAndPolicyTests
{
    [Theory]
    [InlineData("one@example.invalid;two@example.invalid", true)]
    [InlineData("one@example.invalid;invalid", false)]
    [InlineData("one@example.invalid\r\nBcc: hidden@example.invalid", false)]
    public void ValidatesEveryRecipientAndRejectsHeaderInjection(string recipients, bool expected) => Assert.Equal(expected, InvoicePolicy.ValidRecipients(recipients));
    [Fact] public void ExportUsesLegacyRoundedUnitPriceWithoutChangingSavedNet()
    {
        var input = DomainTests.Input(); input.Lines[0].UnitPrice = 0.5m; input.Lines[0].AdminPercent = 0;
        var invoice = new Invoice { Data = input, Totals = InvoicePolicy.Calculate(input) };
        Assert.Equal(1, invoice.Totals.Net);
        var row = Assert.Single(NavisionExportPolicy.Rows(invoice, 1));
        Assert.Equal("0", row[Array.IndexOf(NavisionExportPolicy.Columns, "Unit_Price")]);
        Assert.Equal(1, invoice.Totals.Net);
    }
    [Fact] public void DifferentLineCurrencyRequiresItsOwnRate()
    {
        var input = DomainTests.Input(); input.Lines[0].Currency = "EUR";
        Assert.Throws<BusinessException>(() => InvoicePolicy.Calculate(input));
        input.Lines[0].ExchangeRate = 400;
        Assert.Equal(8000000, InvoicePolicy.Calculate(input).Net);
        input.Lines[0].Currency = "HUF";
        Assert.Throws<BusinessException>(() => InvoicePolicy.Calculate(input));
    }
    [Theory]
    [InlineData("Server=production;Database=BillingRequest_Refactoring;Integrated Security=true;Encrypt=true")]
    [InlineData("Server=dev2;Database=BillingRequest;Integrated Security=true;Encrypt=true")]
    [InlineData("Server=dev2;Database=master;Integrated Security=true;Encrypt=true")]
    [InlineData("Server=dev2;Database=BillingRequest_Refactoring;Integrated Security=true;Encrypt=false")]
    [InlineData("Server=dev2;Database=BillingRequest_Refactoring;Integrated Security=true;Encrypt=true;TrustServerCertificate=true")]
    [InlineData("Server=dev2;Database=BillingRequest_Refactoring;Integrated Security=true;Encrypt=true;Failover Partner=other")]
    public void RejectsUnapprovedDatabaseTargets(string connection) => Assert.Throws<InvalidOperationException>(() => DatabaseTargets.Dev2(connection));
    [Fact] public void AllowsOnlyNamedRefactoringDatabase() => Assert.Contains("BillingRequest_Refactoring", DatabaseTargets.Dev2());
    [Fact]
    public void Legacy_connection_is_forced_to_exact_read_only_source()
    {
        var connection = DatabaseTargets.LegacyReadOnly($"Server={DatabaseTargets.AuthorizedEndpoint};Database=BillingRequest_Refactoring;User ID=test;Password=test;Encrypt=false");
        var parsed = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection);
        Assert.Equal(DatabaseTargets.LegacyDatabase, parsed.InitialCatalog);
        Assert.Equal(Microsoft.Data.SqlClient.ApplicationIntent.ReadOnly, parsed.ApplicationIntent);
        Assert.Throws<InvalidOperationException>(() => DatabaseTargets.LegacyReadOnly("Server=other;Database=BillingRequest;Integrated Security=true;Encrypt=true"));
    }
    [Fact] public void AllowsExplicitDevelopmentEndpointWithUserSuppliedEncryptionSetting()
        => Assert.Contains(DatabaseTargets.AuthorizedEndpoint, DatabaseTargets.Dev2($"Server={DatabaseTargets.AuthorizedEndpoint};Database=BillingRequest_Refactoring;User ID=test;Password=test;Encrypt=false"));
    [Theory]
    [InlineData(@"10.0.1.17\PSDEV2,15001", "BillingRequest")]
    [InlineData(@"10.0.1.17\PSDEV2,1433", "BillingRequest_Refactoring")]
    [InlineData(@"10.0.1.17\OTHER,15001", "BillingRequest_Refactoring")]
    public void RejectsOtherDatabasePortOrInstanceAtSuppliedAddress(string server, string database)
        => Assert.Throws<InvalidOperationException>(() => DatabaseTargets.Dev2($"Server={server};Database={database};User ID=test;Password=test;Encrypt=false"));
    [Fact] public async Task SqliteMigrationsApplyAndAreRepeatable()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        await using var db = new SqliteBillingDbContext(new DbContextOptionsBuilder<SqliteBillingDbContext>().UseSqlite(connection).Options);
        await db.Database.MigrateAsync(); await db.Database.MigrateAsync();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync()); Assert.Equal(0, await db.Invoices.CountAsync());
        Assert.Equal(0, await db.Attachments.CountAsync()); Assert.Equal(0, await db.MasterData.CountAsync());
    }
    [Fact] public async Task CoreBusinessIdsAreIntegerGeneratedKeys()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        await using var db = new SqliteBillingDbContext(new DbContextOptionsBuilder<SqliteBillingDbContext>().UseSqlite(connection).Options);
        await db.Database.MigrateAsync();
        var invoiceId = db.Model.FindEntityType(typeof(Invoice))!.FindProperty(nameof(Invoice.Id))!;
        var ruleId = db.Model.FindEntityType(typeof(BillingRule))!.FindProperty(nameof(BillingRule.Id))!;
        Assert.Equal(typeof(int), invoiceId.ClrType);
        Assert.Equal(typeof(int), ruleId.ClrType);
        Assert.Equal(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAdd, invoiceId.ValueGenerated);
        Assert.Equal(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAdd, ruleId.ValueGenerated);
    }
    private static async Task InsertRow(SqliteConnection connection, string table, Dictionary<string, object?> values)
    {
        var decimals = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "ExchangeRate", "AdminVatPercent", "Quantity", "UnitPrice", "VatPercent", "AdminPercent", "NetAmount" };
        var columns = new List<(string Name, string Type, bool Required, bool PrimaryKey)>();
        await using (var schema = connection.CreateCommand())
        {
            schema.CommandText = $"PRAGMA table_info(\"{table}\")";
            await using var reader = await schema.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                columns.Add((reader.GetString(1), reader.GetString(2), reader.GetInt32(3) == 1, reader.GetInt32(5) == 1));
        }

        await using var command = connection.CreateCommand();
        var inserted = columns.Where(x => !(x.PrimaryKey && x.Type.Contains("INT", StringComparison.OrdinalIgnoreCase) && !values.ContainsKey(x.Name))).ToList();
        command.CommandText = $"INSERT INTO \"{table}\" ({string.Join(", ", inserted.Select(x => $"\"{x.Name}\""))}) VALUES ({string.Join(", ", inserted.Select((_, i) => $"$p{i}"))})";
        for (var i = 0; i < inserted.Count; i++)
        {
            var column = inserted[i];
            var value = values.TryGetValue(column.Name, out var supplied)
                ? supplied
                : column.Required ? column.Type.Contains("INT", StringComparison.OrdinalIgnoreCase) ? 0 : decimals.Contains(column.Name) ? "0" : "" : DBNull.Value;
            command.Parameters.AddWithValue($"$p{i}", value ?? DBNull.Value);
        }
        await command.ExecuteNonQueryAsync();
    }
    [Theory]
    [InlineData(1, 1, 2, "2026-01-20", 15, 1, "2026-02-15")]
    [InlineData(1, 1, 1, "2026-01-20", 15, 1, "2026-01-15")]
    [InlineData(1, 1, 3, "2026-01-20", 15, 1, "2026-03-15")]
    [InlineData(1, 1, 3, "2026-01-10", 15, 1, "2026-01-15")]
    [InlineData(2, 3, 2, "2026-02-10", 31, 3, "2026-03-28")]
    public void PreservesSqlCalendarBranches(int frequencyId, int months, int flag, string reference, int day, int month, string expected)
        => Assert.Equal(DateOnly.Parse(expected), LegacyCalendarPolicy.InvoiceDate(day, frequencyId, months, flag, DateOnly.Parse(reference), month));
    [Fact] public void FixedFeesAndDifferentAdminVatAreCalculatedOnServer()
    {
        var input = DomainTests.Input(); input.AdminVatPercent = 0; input.FixedAdminCosts.Add(new() { JobNumber = "J1", NetAmount = 1000 });
        var total = InvoicePolicy.Calculate(input); Assert.Equal(2000, total.AdminNet); Assert.Equal(5400, total.Vat); Assert.Equal(27400, total.Gross);
    }
    [Fact] public void LongDescriptionsKeepAllCharacters() { var text = new string('x', 121); var chunks = NavisionExportPolicy.SplitDescription(text); Assert.Equal(text, string.Concat(chunks)); Assert.All(chunks, x => Assert.InRange(x.Length, 1, 50)); }
}
