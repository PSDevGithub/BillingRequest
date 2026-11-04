using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using BillingRequest.LegacyImport;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BillingRequest.Tests;

public sealed class Br12LegacyImportTests
{
    [Fact]
    public async Task Imports_complete_package_preserves_history_and_is_idempotent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SqliteBillingDbContext(new DbContextOptionsBuilder<SqliteBillingDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var package = Package();
        var importer = new LegacyImporter(db);

        var first = await importer.ImportAsync(package, "PACKAGE-HASH");
        db.ChangeTracker.Clear();
        var second = await importer.ImportAsync(package, "PACKAGE-HASH");

        Assert.Equal(JsonSerializer.Serialize(first.Source, LegacyPackageCodec.JsonOptions), JsonSerializer.Serialize(first.Target, LegacyPackageCodec.JsonOptions));
        Assert.True(first.Imported >= 9);
        Assert.Equal(0, second.Imported);
        Assert.True(second.Unchanged >= 9);
        Assert.Single(await db.Invoices.ToListAsync());
        Assert.Single(await db.Rules.ToListAsync());
        Assert.Single(await db.RuleJobs.ToListAsync());
        Assert.Single(await db.RuleJobHistory.ToListAsync());
        Assert.Single(await db.Attachments.ToListAsync());
        Assert.Single(await db.DispatchMessages.ToListAsync());
        Assert.Equal(123.45m, (await db.Invoices.SingleAsync()).Totals.Net); // történeti érték, nincs újraszámítás
        Assert.StartsWith("Legacy:", (await db.Set<AuditEntry>().SingleAsync()).Action);
        Assert.Equal(DispatchState.Sent, (await db.DispatchMessages.SingleAsync()).State);
        Assert.Equal(2, await db.LegacyImportRuns.CountAsync(x => x.Status == LegacyImportStatus.Succeeded));
    }

    [Fact]
    public void Rejects_broken_references_duplicate_ids_and_attachment_hashes()
    {
        var package = Package();
        package.Invoices[0].RuleLegacyId = "missing";
        package.Invoices[0].Attachments[0].Sha256 = new string('0', 64);
        package.MasterData.Add(package.MasterData[0]);

        var errors = LegacyPackageValidator.Validate(package).Errors;

        Assert.Contains(errors, x => x.Contains("ismeretlen szabályhivatkozás"));
        Assert.Contains(errors, x => x.Contains("hibás SHA-256"));
        Assert.Contains(errors, x => x.Contains("ismétlődő legacyId"));
    }

    [Fact]
    public async Task Rejects_changed_content_under_an_imported_package_id()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SqliteBillingDbContext(new DbContextOptionsBuilder<SqliteBillingDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var importer = new LegacyImporter(db);
        var package = Package();
        await importer.ImportAsync(package, "HASH-1");

        await Assert.ThrowsAsync<InvalidOperationException>(() => importer.ImportAsync(package, "HASH-2"));
    }

    private static LegacyImportPackage Package()
    {
        var bytes = Encoding.UTF8.GetBytes("legacy attachment");
        var invoice = new LegacyInvoiceRow
        {
            LegacyId = "IH-42", Number = 42, Version = 3, Status = RequestStatus.Completed, Posted = true,
            Input = new InvoiceInput { Name = "Történeti számla", Company = "HU_PS", CustomerCode = "C-1", CustomerName = "Ügyfél", InvoiceDate = new DateOnly(2024, 1, 31), Currency = "EUR", Lines = [new LineInput { JobNumber = "J-1", Description = "Munka", Quantity = 1, UnitPrice = 10 }] },
            Totals = new InvoiceCalculation(new DateOnly(2024, 3, 1), new DateOnly(2024, 1, 31), 123.45m, 6m, 34.95m, 164.40m, [new LineAmounts(10, 10, 0, 2.7m, 12.7m)]),
            CalculationVersion = "Legacy-2024", CreatedBy = "legacy-user", RuleLegacyId = "RH-7", ExportBatchLegacyId = "EXP-1",
            History = [new LegacyAuditRow { LegacyId = "SH-1", At = DateTimeOffset.Parse("2024-01-31T10:00:00+01:00"), Actor = "legacy-user", Action = "Approved", Description = "Régi jóváhagyás", Snapshot = "{}" }],
            Attachments = [new LegacyAttachmentRow { LegacyId = "ATT-1", FileName = "legacy.txt", ContentType = "text/plain", Base64Content = Convert.ToBase64String(bytes), Sha256 = Convert.ToHexString(SHA256.HashData(bytes)), UploadedAt = DateTimeOffset.Parse("2024-01-31T10:00:00+01:00"), UploadedBy = "legacy-user" }],
            Dispatches = [new LegacyDispatchRow { LegacyId = "MAIL-1", Recipient = "historical@example.invalid", Subject = "Régi levél", Body = "Történeti tartalom", CreatedAt = DateTimeOffset.Parse("2024-02-01T10:00:00+01:00"), SentAt = DateTimeOffset.Parse("2024-02-01T10:01:00+01:00"), ProviderMessageId = "legacy-1" }]
        };
        var rule = new LegacyRuleRow
        {
            LegacyId = "RH-7", Number = 7, Version = 2, Name = "Havi szabály", Company = "HU_PS", CreatedBy = "legacy-user", TemplateInvoiceLegacyId = "IH-42",
            Input = new RuleInput { Name = "Havi szabály", StartDate = new DateOnly(2024, 1, 1), InvoiceDay = 1, FrequencyMonths = 1 },
            History = [new LegacyRuleAuditRow { LegacyId = "RA-1", At = DateTimeOffset.Parse("2024-01-01T08:00:00+01:00"), Actor = "legacy-user", Action = "Created", Snapshot = "{}" }],
            Statuses = [new LegacyRuleStatusRow { LegacyId = "RS-1", Active = true, EffectiveFrom = new DateOnly(2024, 1, 1), Sequence = 1, Reason = "Létrehozás" }]
            ,Jobs = [new LegacyRuleJobRow { LegacyId="RB-1", LegacyJobId=123, JobNumber="J-1", ValidFrom=new(2024,1,1), CreatedAt=DateTimeOffset.Parse("2024-01-01T08:00:00+01:00"), ModifiedAt=DateTimeOffset.Parse("2024-01-01T08:00:00+01:00"), CreatedBy="legacy-user", ModifiedBy="legacy-user",
                History=[new LegacyRuleJobHistoryRow{LegacyId="RBH-1",JobNumber="J-1",ValidFrom=new(2024,1,1),At=DateTimeOffset.Parse("2024-01-01T08:00:00+01:00"),Actor="legacy-user"}] }]
        };
        return new LegacyImportPackage
        {
            PackageId = "test-package-1", ExportedAt = DateTimeOffset.Parse("2026-09-25T10:00:00+02:00"), SourceFingerprint = "source-backup-hash",
            Invoices = [invoice], Rules = [rule],
            MasterData = [new LegacyMasterDataRow { LegacyId = "CUSTOMER-1", Input = new MasterDataInput { Kind = MasterDataKind.Customer, Company = "HU_PS", Code = "C-1", Name = "Ügyfél" } }],
            ExchangeRates = [new LegacyExchangeRateRow { LegacyId = "RATE-1", Company = "HU_PS", Currency = "EUR", Date = new DateOnly(2024, 1, 31), HufPerUnit = 390 }],
            JobAccess = [new LegacyJobAccessRow { LegacyId = "ACCESS-1", Subject = "legacy-user", Company = "HU_PS", JobNumber = "J-1", CanEdit = true }],
            ExportBatches = [new LegacyExportBatchRow { LegacyId = "EXP-1", FileName = "legacy-export.xlsx", CreatedAt = DateTimeOffset.Parse("2024-02-01T09:00:00+01:00"), Actor = "legacy-user", InvoiceCount = 1, Base64Content = Convert.ToBase64String(bytes), Sha256 = Convert.ToHexString(SHA256.HashData(bytes)) }]
        };
    }
}
