using BillingRequest.Application;
using BillingRequest.Contracts;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

if (args.Contains("--inspect-business-central"))
{
    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(6) };
    var snapshot = await new BusinessCentralReferenceDataSource(http, Options.Create(ReferenceOptions())).Fetch(CancellationToken.None);
    Console.WriteLine("Business Central source read succeeded.");
    Console.WriteLine("Master rows: " + snapshot.MasterData.Count);
    Console.WriteLine("Exchange rates: " + snapshot.ExchangeRates.Count);
    foreach (var group in snapshot.MasterData.GroupBy(x => $"{x.Input.Company}/{x.Input.Kind}").OrderBy(x => x.Key)) Console.WriteLine($"{group.Key}: {group.Count()}");
    return;
}

if (args.Contains("--inspect-senior-planning"))
{
    var source = new SqlSeniorPlanningSource(Options.Create(ReferenceOptions()));
    var snapshot = await source.Read(["VEO00102"], new DateOnly(2026, 6, 1), new DateOnly(2026, 12, 1), "EUR", CancellationToken.None);
    Console.WriteLine("Senior Planning read-only source read succeeded.");
    Console.WriteLine("Rows: " + snapshot.Rows.Count);
    Console.WriteLine("Resources: " + string.Join(',', snapshot.Rows.Select(x => x.ResourceCode).Distinct().Order()));
    Console.WriteLine("Monthly actual rows: " + snapshot.Rows.Count(x => x.Actual));
    Console.WriteLine("Monthly plan rows: " + snapshot.Rows.Count(x => !x.Actual));
    Console.WriteLine("Currency history rows: " + snapshot.Rates.Count);
    foreach (var rate in snapshot.Rates.TakeLast(12)) Console.WriteLine($"Rate {rate.Currency} from {rate.From:yyyy-MM}: {rate.HufPerUnit}");
    return;
}

if (args.Contains("--inspect-dev2") || args.Contains("--apply-dev2") || args.Contains("--reset-dev2") || args.Contains("--repair-rule-jobs-dev2") || args.Contains("--smoke-dev2") || args.Contains("--measure-performance-dev2") || args.Contains("--sync-reference-dev2") || args.Contains("--repair-invoice-lookups-dev2") || args.Contains("--inspect-document-dev2") || args.Contains("--send-test-email-dev2") || args.Contains("--inspect-test-email-dev2") || args.Contains("--promote-developer-dev2") || args.Contains("--generate-rules-dev2"))
{
    var connection = DatabaseTargets.Dev2(Environment.GetEnvironmentVariable("BILLINGREQUEST_DEV2_CONNECTION"));
    using var db = new SqlServerBillingDbContext(new DbContextOptionsBuilder<SqlServerBillingDbContext>().UseSqlServer(connection).Options);
    await db.Database.OpenConnectionAsync();
    await using var command = db.Database.GetDbConnection().CreateCommand();
    command.CommandText = "SELECT DB_NAME()";
    var actual = Convert.ToString(await command.ExecuteScalarAsync());
    if (!string.Equals(actual, DatabaseTargets.AllowedDatabase, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Unexpected database. No changes applied.");
    Console.WriteLine("Connected to authorized database: dev2 / " + actual);
    command.CommandText = "SELECT COUNT(*) FROM sys.tables WHERE name <> '__EFMigrationsHistory'";
    Console.WriteLine("User table count: " + await command.ExecuteScalarAsync());
    command.CommandText = "SELECT CONCAT((SELECT COUNT_BIG(*) FROM dbo.Invoices),'|',(SELECT COUNT_BIG(*) FROM dbo.Rules),'|',(SELECT COUNT_BIG(*) FROM dbo.LegacyImportMappings))";
    Console.WriteLine("Core row counts (invoices|rules|legacy mappings): " + await command.ExecuteScalarAsync());
    command.CommandText = "SELECT CONCAT((SELECT COUNT_BIG(*) FROM dbo.InvoiceLines),'|',(SELECT COUNT_BIG(*) FROM dbo.FixedAdminCosts),'|',(SELECT COUNT_BIG(*) FROM dbo.AuditEntry),'|',(SELECT COUNT_BIG(*) FROM dbo.RuleHistory),'|',(SELECT COUNT_BIG(*) FROM dbo.RuleStatuses),'|',(SELECT COUNT_BIG(*) FROM dbo.DispatchMessages),'|',(SELECT COUNT_BIG(*) FROM dbo.Attachments))";
    Console.WriteLine("Related row counts (lines|admin|invoice audit|rule audit|rule status|dispatch|attachments): " + await command.ExecuteScalarAsync());
    command.CommandText = "IF OBJECT_ID(N'dbo.RuleJobs',N'U') IS NULL SELECT N'not migrated' ELSE SELECT CONCAT((SELECT COUNT_BIG(*) FROM dbo.RuleJobs),'|',(SELECT COUNT_BIG(*) FROM dbo.RuleJobHistory),'|',(SELECT COUNT_BIG(*) FROM dbo.Rules r WHERE NOT EXISTS (SELECT 1 FROM dbo.RuleJobs j WHERE j.RuleId=r.Id AND j.Obsolete=0)))";
    Console.WriteLine("Rule job lifecycle rows (jobs|history|rules without active job): " + await command.ExecuteScalarAsync());
    command.CommandText = "SELECT COUNT(*) FROM sys.objects WHERE is_ms_shipped = 0 AND type IN ('V','P','FN','IF','TF','TR')";
    Console.WriteLine("Business views/procedures/functions/triggers: " + await command.ExecuteScalarAsync());
    command.CommandText = "SELECT CONCAT([Data_Kind],':',COUNT_BIG(*)) AS [count] FROM dbo.MasterData GROUP BY [Data_Kind] ORDER BY [Data_Kind] FOR JSON PATH";
    Console.WriteLine("Master data counts by kind: " + await command.ExecuteScalarAsync());
    command.CommandText = "SELECT CONCAT((SELECT COUNT_BIG(*) FROM dbo.MasterData WHERE Data_Kind=1 AND Data_JobCategory=N'Non Chargeable'),'|',(SELECT COUNT_BIG(*) FROM dbo.MasterData WHERE Data_Kind=1 AND Data_JobCategory=N'Chargeable'),'|',(SELECT COUNT_BIG(*) FROM dbo.Forecasts))";
    Console.WriteLine("Job categories and planning rows (NCH|CH|forecast): " + await command.ExecuteScalarAsync());
    command.CommandText = @"SELECT COUNT_BIG(*) FROM (
        SELECT d.Company,l.VatCode FROM dbo.InvoiceLines l JOIN dbo.InvoiceDetails d ON d.InvoiceId=l.InvoiceInputInvoiceId
        WHERE l.VatCode<>N'' GROUP BY d.Company,l.VatCode) x";
    Console.WriteLine("Distinct historical company/VAT codes: " + await command.ExecuteScalarAsync());
    command.CommandText = "SELECT CONCAT((SELECT COUNT_BIG(*) FROM dbo.InvoiceDetails WHERE PaymentTermCode=''),'|',(SELECT COUNT_BIG(*) FROM dbo.RuleInvoiceDetails WHERE PaymentTermCode=''))";
    Console.WriteLine("Blank payment term codes (invoices|rules): " + await command.ExecuteScalarAsync());
    command.CommandText = @"SELECT STRING_AGG(CONCAT(t.name,N':',TYPE_NAME(c.system_type_id),N':',c.is_identity),N'|')
        FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id AND c.name=N'Id'
        WHERE t.name IN (N'Invoices',N'Rules')";
    Console.WriteLine("Public identity schema (table:type:is_identity): " + await command.ExecuteScalarAsync());
    command.CommandText = "SELECT CASE WHEN COL_LENGTH(N'dbo.LegacyImportMappings',N'TargetLegacyId') IS NULL THEN 0 ELSE 1 END";
    var directLegacyKeys = Convert.ToInt32(await command.ExecuteScalarAsync()) == 1;
    command.CommandText = directLegacyKeys
        ? @"SELECT CONCAT((SELECT COUNT_BIG(*) FROM dbo.LegacyImportMappings m JOIN dbo.Invoices i ON i.Id=m.TargetLegacyId WHERE m.EntityType=N'invoice' AND TRY_CONVERT(int,m.LegacyId)<>i.Id),N'|',(SELECT COUNT_BIG(*) FROM dbo.LegacyImportMappings m JOIN dbo.Rules r ON r.Id=m.TargetLegacyId WHERE m.EntityType=N'rule' AND TRY_CONVERT(int,m.LegacyId)<>r.Id),N'|',(SELECT MAX(Id) FROM dbo.Invoices),N'|',(SELECT MAX(Id) FROM dbo.Rules),N'|',CONVERT(bigint,IDENT_CURRENT(N'dbo.Invoices')),N'|',CONVERT(bigint,IDENT_CURRENT(N'dbo.Rules')))"
        : @"SELECT CONCAT((SELECT COUNT_BIG(*) FROM dbo.LegacyImportMappings m JOIN dbo.InvoiceIdentity i ON i.InvoiceId=m.TargetId WHERE m.EntityType=N'invoice' AND TRY_CONVERT(int,m.LegacyId)<>i.Number),N'|',(SELECT COUNT_BIG(*) FROM dbo.LegacyImportMappings m JOIN dbo.RuleIdentity r ON r.RuleId=m.TargetId WHERE m.EntityType=N'rule' AND TRY_CONVERT(int,m.LegacyId)<>r.Number),N'|',(SELECT MAX(Number) FROM dbo.InvoiceIdentity),N'|',(SELECT MAX(Number) FROM dbo.RuleIdentity),N'|',CONVERT(bigint,IDENT_CURRENT(N'dbo.InvoiceIdentity')),N'|',CONVERT(bigint,IDENT_CURRENT(N'dbo.RuleIdentity')))";
    Console.WriteLine("Legacy identity mismatches and counters (invoice mismatch|rule mismatch|max invoice|max rule|invoice current|rule current): " + await command.ExecuteScalarAsync());
    var pending = (await db.Database.GetPendingMigrationsAsync()).ToArray();
    Console.WriteLine("Pending migrations: " + string.Join(", ", pending));
    if (args.Contains("--reset-dev2"))
    {
        db.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
        await db.Database.ExecuteSqlRawAsync(@"
DECLARE @sql nvarchar(max)=N'';
SELECT @sql += N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) + N'.' + QUOTENAME(OBJECT_NAME(parent_object_id)) + N' DROP CONSTRAINT ' + QUOTENAME(name) + N';' + CHAR(10)
FROM sys.foreign_keys WHERE is_ms_shipped=0;
EXEC sys.sp_executesql @sql;
SET @sql=N'';
SELECT @sql += N'DROP TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N';' + CHAR(10)
FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id WHERE t.is_ms_shipped=0;
EXEC sys.sp_executesql @sql;");
        await db.Database.MigrateAsync();
        await db.Database.ExecuteSqlRawAsync(@"IF NOT EXISTS (SELECT 1 FROM dbo.BackgroundLeases WHERE Name=N'generation')
            INSERT dbo.BackgroundLeases(Name,Owner,LeaseUntil) VALUES(N'generation',NULL,NULL);");
        Console.WriteLine("Authorized dev2 schema rebuild completed; fresh legacy primary-key baseline applied.");
    }
    if (args.Contains("--apply-dev2")) { await db.Database.MigrateAsync(); Console.WriteLine("Migrations applied to the authorized refactoring database."); }
    if (args.Contains("--promote-developer-dev2"))
    {
        await db.Database.MigrateAsync();
        var subject = Environment.GetEnvironmentVariable("BILLINGREQUEST_DEVELOPER_SUBJECT")?.Trim();
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 100 || subject.Any(char.IsControl)) throw new InvalidOperationException("A Developer felhasználó azonosítója érvénytelen.");
        var profile = await db.UserProfiles.SingleOrDefaultAsync(x => x.Subject == subject) ?? throw new InvalidOperationException("A megadott felhasználói profil nem található.");
        profile.Role = UserRole.Developer; profile.LegacyUserType = 0; profile.RoleManagedManually = true;
        await db.SaveChangesAsync();
        Console.WriteLine("Developer role applied to the requested dev2 user profile.");
    }
    if (args.Contains("--generate-rules-dev2"))
    {
        if (pending.Length != 0) throw new InvalidOperationException("A dev2 adatbázis migrációra vár; generálás nem indult.");
        var result = await new ScheduledGenerationJob(db, TimeProvider.System)
            .Run(TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest"), CancellationToken.None);
        Console.WriteLine($"Scheduled rule generation completed on dev2. Created forms: {result.Created}. Rule errors: {result.Errors.Count}.");
    }
    if (args.Contains("--repair-rule-jobs-dev2"))
    {
        await db.Database.ExecuteSqlRawAsync(@"
WITH JobSource AS (
    SELECT r.[Id] RuleId,l.[JobNumber]
    FROM [Rules] r JOIN [InvoiceLines] l ON l.[InvoiceInputInvoiceId]=r.[TemplateInvoiceId]
    WHERE l.[JobNumber]<>N''
    UNION
    SELECT r.[Id],c.[JobNumber]
    FROM [Rules] r JOIN [FixedAdminCosts] c ON c.[InvoiceInputInvoiceId]=r.[TemplateInvoiceId]
    WHERE c.[JobNumber]<>N''
)
INSERT INTO [RuleJobs] ([Id],[RuleId],[JobNumber],[LegacyJobId],[Obsolete],[ValidFrom],[ValidTo],[CreatedBy],[ModifiedBy],[CreatedAt],[ModifiedAt])
SELECT NEWID(),s.RuleId,s.JobNumber,NULL,0,r.[Data_StartDate],NULL,N'template-backfill',N'template-backfill',SYSDATETIMEOFFSET(),SYSDATETIMEOFFSET()
FROM JobSource s JOIN [Rules] r ON r.Id=s.RuleId
WHERE NOT EXISTS (SELECT 1 FROM [RuleJobs] j WHERE j.RuleId=s.RuleId AND j.JobNumber=s.JobNumber);

INSERT INTO [RuleJobHistory] ([Id],[RuleJobId],[RuleId],[JobNumber],[Obsolete],[ValidFrom],[ValidTo],[Actor],[At])
SELECT NEWID(),j.Id,j.RuleId,j.JobNumber,j.Obsolete,j.ValidFrom,j.ValidTo,N'template-backfill',j.CreatedAt
FROM [RuleJobs] j WHERE j.CreatedBy=N'template-backfill'
AND NOT EXISTS (SELECT 1 FROM [RuleJobHistory] h WHERE h.RuleJobId=j.Id);");
        Console.WriteLine("Rule job backfill completed from imported template invoice lines.");
    }
    if (args.Contains("--smoke-dev2")) await Dev2Smoke.Run(db);
    if (args.Contains("--measure-performance-dev2"))
    {
        command.CommandText = @"SELECT CONCAT(COUNT_BIG(*),'|',COALESCE(MAX(CAST(r.[Id] AS nvarchar(30))),''))
            FROM dbo.Rules r LEFT JOIN dbo.Invoices i ON i.Id=r.TemplateInvoiceId
            WHERE r.Archived=0 AND r.TemplateInvoiceId IS NOT NULL AND (i.Id IS NULL OR i.Archived=1)";
        Console.WriteLine("Active rules with unavailable template (count|max rule number): " + await command.ExecuteScalarAsync());
        var currentUser = new PerformanceUser();
        var operations = new EfOperationsStore(db);
        var billing = new BillingService(new EfBillingStore(db, currentUser), currentUser, TimeProvider.System, operations);
        var timer = System.Diagnostics.Stopwatch.StartNew();
        var rules = await billing.Rules(CancellationToken.None);
        timer.Stop();
        Console.WriteLine($"Rule list query: {rules.Count} rows in {timer.ElapsedMilliseconds} ms");
        timer.Restart();
        var page = await billing.List(new InvoiceListQuery { Page = 1, PageSize = 50, SortColumn = 0, Descending = true }, CancellationToken.None);
        timer.Stop();
        Console.WriteLine($"Paged invoice query: {page.Items.Count}/{page.Total} rows in {timer.ElapsedMilliseconds} ms");
        timer.Restart();
        var templates = await billing.List(new InvoiceListQuery { Search = "HOLD", Page = 1, PageSize = 30, SortColumn = 2 }, CancellationToken.None);
        timer.Stop();
        Console.WriteLine($"Template name search: {templates.Items.Count}/{templates.Total} rows in {timer.ElapsedMilliseconds} ms");
        timer.Restart();
        var lookup = await operations.MasterData(MasterDataKind.Job, "HU_PS", "", false, 30, CancellationToken.None);
        timer.Stop();
        Console.WriteLine($"Limited job lookup: {lookup.Count}/30 rows in {timer.ElapsedMilliseconds} ms");
        timer.Restart();
        var responsibleOptions = await billing.ResponsibleOptions(new InvoiceListQuery(), CancellationToken.None);
        timer.Stop();
        Console.WriteLine($"Responsible filter options: {responsibleOptions.People.Count} people, other={responsibleOptions.HasOther} in {timer.ElapsedMilliseconds} ms");
        if (responsibleOptions.People.FirstOrDefault() is { } responsible)
        {
            timer.Restart();
            var responsiblePage = await billing.List(new InvoiceListQuery
            {
                Page = 1, PageSize = 50, SortColumn = 0, Descending = true,
                ResponsibleFilter = true, Responsible = responsible.Id
            }, CancellationToken.None);
            timer.Stop();
            Console.WriteLine($"Responsible-filtered invoice query: {responsiblePage.Items.Count}/{responsiblePage.Total} rows in {timer.ElapsedMilliseconds} ms");
        }
    }
    if (args.Contains("--sync-reference-dev2"))
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(6) };
        var source = new BusinessCentralReferenceDataSource(http, Options.Create(ReferenceOptions()));
        var result = await new ReferenceDataSyncService(new EfOperationsStore(db), source, new PerformanceUser(), TimeProvider.System).Run(CancellationToken.None);
        Console.WriteLine($"Reference sync: {result.Run.Status}; inserted={result.Run.Inserted}; updated={result.Run.Updated}; inactive={result.Run.Inactivated}; unchanged={result.Run.Unchanged}; errors={result.Run.Errors}");
        foreach (var error in result.Errors.Take(20)) Console.WriteLine($"ERROR {error.Scope}: {error.Message}");
        if (result.Run.Status == "Failed") Environment.ExitCode = 2;
    }
    if (args.Contains("--repair-invoice-lookups-dev2"))
    {
        command.CommandText = @"WITH VatUsage AS (
                SELECT d.Company,l.VatCode,l.VatPercent,COUNT_BIG(*) Uses,
                    ROW_NUMBER() OVER(PARTITION BY d.Company,l.VatCode ORDER BY COUNT_BIG(*) DESC,l.VatPercent DESC) rn
                FROM dbo.InvoiceLines l JOIN dbo.InvoiceDetails d ON d.InvoiceId=l.InvoiceInputInvoiceId
                WHERE l.VatCode<>N'' GROUP BY d.Company,l.VatCode,l.VatPercent)
            SELECT Company,VatCode,VatPercent FROM VatUsage WHERE rn=1 ORDER BY Company,VatCode";
        var historical = new List<(string Company, string Code, decimal Percent)>();
        await using (var reader = await command.ExecuteReaderAsync())
            while (await reader.ReadAsync()) historical.Add((reader.GetString(0), reader.GetString(1), reader.GetDecimal(2)));
        var existing = await db.MasterData.Where(x => x.Data.Kind == MasterDataKind.VatCode).ToListAsync();
        var inserted = 0;
        foreach (var row in historical.Where(row => !existing.Any(x => x.Data.Company == row.Company && x.Data.Code == row.Code)))
        {
            db.MasterData.Add(new BillingRequest.Domain.MasterDataEntry
            {
                Version = 1, SourceSystem = "Legacy-derived", LastSyncedAt = DateTimeOffset.UtcNow,
                Data = new MasterDataInput { Kind = MasterDataKind.VatCode, Company = row.Company, Code = row.Code, Name = row.Code, NumericValue = row.Percent, Active = true }
            });
            inserted++;
        }
        await db.SaveChangesAsync();
        Console.WriteLine($"Invoice lookup repair: inserted {inserted} VAT codes; historical keys {historical.Count}.");
    }
    if (args.Contains("--inspect-document-dev2"))
    {
        var candidates = await db.Invoices.AsNoTracking().Where(x => !x.Archived && x.DocumentNumber != "")
            .OrderByDescending(x => x.InvoiceDate).Select(x => new { x.Company, x.DocumentNumber }).Take(30).ToListAsync();
        if (candidates.Count == 0) throw new InvalidOperationException("No migrated invoice with a document number is available for document verification.");
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        var source = new BusinessCentralDocumentSource(http, Options.Create(ReferenceOptions()));
        foreach (var candidate in candidates)
        {
            var document = await source.Fetch(candidate.Company, candidate.DocumentNumber, CancellationToken.None);
            if (document == null) continue;
            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(document.Content));
            Console.WriteLine($"Business Central PDF read succeeded: company={candidate.Company}; bytes={document.Content.Length}; sha256={hash}");
            return;
        }
        throw new InvalidOperationException($"No Business Central PDF was found for the {candidates.Count} newest migrated document numbers.");
    }
    if (args.Contains("--send-test-email-dev2"))
    {
        command.CommandText = @"SELECT COUNT(*) FROM sys.procedures p
            JOIN sys.schemas s ON s.schema_id = p.schema_id
            WHERE s.name = N'dbo' AND p.name = N'sendMails'";
        if (Convert.ToInt32(await command.ExecuteScalarAsync()) != 1) throw new InvalidOperationException("Expected dbo.sendMails was not found exactly once.");
        command.CommandText = @"SELECT COUNT(*) FROM sys.parameters pa
            JOIN sys.procedures p ON p.object_id = pa.object_id JOIN sys.schemas s ON s.schema_id = p.schema_id
            WHERE s.name=N'dbo' AND p.name=N'sendMails' AND pa.name IN
            (N'@Profile_name',N'@Recipients',N'@Copy_recipients',N'@Blind_copy_recipients',N'@Subject',N'@Body',N'@FileName')";
        if (Convert.ToInt32(await command.ExecuteScalarAsync()) != 7) throw new InvalidOperationException("dbo.sendMails does not expose the expected seven-parameter contract.");
        command.CommandText = "SELECT OBJECT_DEFINITION(OBJECT_ID(N'dbo.sendMails'))";
        var definition = Convert.ToString(await command.ExecuteScalarAsync()) ?? "";
        if (!definition.Contains("sp_send_dbmail", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("dbo.sendMails is not a Database Mail wrapper.");
        const string recipient = "richard.havasi@ps-bpo.com";
        var sender = new StoredProcedureEmailSender(new EmailDeliveryOptions
        {
            ProfileName = "BillingRequestEmailProfile",
            AllowedTestRecipient = recipient,
            TimeoutSeconds = 30
        }, connection);
        var result = await sender.Send(new EmailEnvelope(
            "br10-authorized-test-" + DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss"), recipient,
            "[BillingRequest Refactoring] BR-10 Database Mail teszt",
            "<p>Ez egy engedélyezett BR-10 teszt e-mail.</p><p>A levelet a refaktorált Service a régi <code>dbo.sendMails</code> Database Mail eljáráson keresztül küldte.</p>", []), CancellationToken.None);
        Console.WriteLine("Test email submitted through dbo.sendMails.");
        Console.WriteLine("Recipient: " + recipient);
        Console.WriteLine("Delivery reference: " + result.ProviderMessageId);
    }
    if (args.Contains("--inspect-test-email-dev2"))
    {
        command.CommandText = @"SELECT TOP (1) CAST(mailitem_id AS nvarchar(30)) + N'|' + sent_status
            FROM msdb.dbo.sysmail_allitems
            WHERE recipients = N'richard.havasi@ps-bpo.com'
              AND subject = N'[BillingRequest Refactoring] BR-10 Database Mail teszt'
            ORDER BY mailitem_id DESC";
        var status = Convert.ToString(await command.ExecuteScalarAsync());
        if (string.IsNullOrWhiteSpace(status)) throw new InvalidOperationException("The BR-10 Database Mail item was not found.");
        var parts = status.Split('|', 2);
        Console.WriteLine("Database Mail item id: " + parts[0]);
        Console.WriteLine("Database Mail status: " + parts[1]);
    }
    return;
}

// Default mode is strictly offline. No connection is configured or opened.
var root = new DirectoryInfo(Directory.GetCurrentDirectory());
while (root != null && !File.Exists(Path.Combine(root.FullName, "BillingRequest.sln"))) root = root.Parent;
if (root == null) throw new InvalidOperationException("Run from the BillingRequest workspace.");
var output = Path.Combine(root.FullName, "docs", "database");
Directory.CreateDirectory(output);
var providers = new[] { "sqlite", "sqlserver" };
foreach (var provider in providers)
{
    var options = new DbContextOptionsBuilder<BillingDbContext>();
    if (provider == "sqlserver") options.UseSqlServer(); // Provider metadata only, no server configured.
    else options.UseSqlite();
    using var context = new BillingDbContext(options.Options);
    var script = context.Database.GenerateCreateScript();
    var header = "-- Generated offline. No connection was opened.\n-- New empty database only; NOT an upgrade script for the legacy database.\n-- Tables, keys and indexes only. Application code owns all business rules.\n\n";
    await File.WriteAllTextAsync(Path.Combine(output, provider + "-schema.sql"), header + script);
    Console.WriteLine($"Generated {provider} schema offline.");
}

static ReferenceDataSourceOptions ReferenceOptions() => new()
{
    Provider = "BusinessCentralSynapse", CredentialPath = Path.Combine(Directory.GetCurrentDirectory(), ".local", "business-central-reference.dpapi"),
    DocumentCredentialPath = Path.Combine(Directory.GetCurrentDirectory(), ".local", "business-central-document.dpapi"),
    DocumentLegacyRoot = @"\\10.0.0.12\data\PS\BillingRequest",
    IntranetCredentialPath = Path.Combine(Directory.GetCurrentDirectory(), ".local", "intranet-reference.dpapi"),
    Server = BusinessCentralReferenceDataSource.AllowedServer, Database = BusinessCentralReferenceDataSource.AllowedDatabase,
    Companies = ["HU_PS", "HU_AAPS", "HU_TSPS"], CommandTimeoutSeconds = 300
};

file sealed class PerformanceUser : ICurrentUser
{
    public string Id => "performance-read-only";
    public UserRole Role => UserRole.Administrator;
}
