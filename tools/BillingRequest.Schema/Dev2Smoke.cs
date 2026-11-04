using BillingRequest.Application;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using BillingRequest.LegacyImport;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.IO.Compression;
using System.Xml.Linq;

internal static class Dev2Smoke
{
    private sealed record SmokeUser(string Id, UserRole Role) : ICurrentUser;
    private sealed class SmokeReferenceSource(ReferenceDataSnapshot snapshot) : IReferenceDataSource
    {
        public ReferenceDataSnapshot Snapshot { get; set; } = snapshot;
        public Task<ReferenceDataSnapshot> Fetch(CancellationToken ct) => Task.FromResult(Snapshot);
    }
    private sealed class SmokeExternalSource(ExternalOperationsSnapshot snapshot) : IExternalOperationsSource
    {
        public ExternalOperationsSnapshot Snapshot { get; set; } = snapshot;
        public Task<ExternalOperationsSnapshot> Fetch(IReadOnlyList<ExternalLedgerCandidate> candidates, CancellationToken ct) => Task.FromResult(Snapshot);
    }

    public static async Task Run(SqlServerBillingDbContext db)
    {
        var ct = CancellationToken.None;
        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any()) throw new InvalidOperationException("Apply pending migrations before the smoke test.");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var user = new SmokeUser("refactoring-smoke", UserRole.Administrator);
        var invoices = new EfBillingStore(db, user);
        var operations = new EfOperationsStore(db);
        var billing = new BillingService(invoices, user, TimeProvider.System, operations);
        var service = new OperationsService(invoices, operations, user, TimeProvider.System);
        var id = 0;
        var createdIds = new List<int>();
        var legacySmokePackageId = "dev2-legacy-import-" + Guid.NewGuid().ToString("N");
        try
        {
            // Generation is a global batch. Isolate the rollback-only smoke rules from migrated
            // historical rules whose business completeness is verified separately.
            await db.Rules.Where(x => !x.Archived).ExecuteUpdateAsync(x => x.SetProperty(rule => rule.Archived, true), ct);
            db.ChangeTracker.Clear();
            var legacyNumber = (await db.Invoices.MaxAsync(x => (long?)x.Id, ct) ?? 0) + 1000000;
            var legacyPackage = new LegacyImportPackage
            {
                PackageId = legacySmokePackageId, ExportedAt = DateTimeOffset.UtcNow, SourceFingerprint = "synthetic-dev2-rollback",
                Invoices = [new LegacyInvoiceRow
                {
                    LegacyId = "invoice-1", Number = legacyNumber, Status = RequestStatus.Completed, Posted = true, CreatedBy = "legacy-smoke",
                    Input = new InvoiceInput { Name = "DEMO legacy import " + Guid.NewGuid().ToString("N"), Company = "HU_PS", CustomerCode = "DEMO-LEGACY", CustomerName = "DEMO legacy customer", InvoiceDate = new(2024, 1, 31), Currency = "EUR", Lines = [new() { JobNumber = "DEMO-LEGACY", Description = "Historical line", Quantity = 1, UnitPrice = 10 }] },
                    Totals = new(new(2024, 3, 1), new(2024, 1, 31), 123.45m, 0, 33.33m, 156.78m, [new(10, 10, 0, 2.7m, 12.7m)]), CalculationVersion = "Legacy-smoke"
                }]
            };
            var legacyResult = await new LegacyImporter(db).ImportAsync(legacyPackage, "DEV2-SMOKE-HASH", ct);
            if (legacyResult.Target.Invoices != 1 || await db.LegacyImportMappings.Where(m => m.PackageId == legacySmokePackageId && m.EntityType == "invoice").Select(m => m.TargetLegacyId).SingleAsync(ct) != legacyNumber)
                throw new InvalidOperationException("SQL legacy import or explicit historical identity mismatch.");
            db.ChangeTracker.Clear();
            var smokeDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow, "Europe/Budapest").DateTime);
            var input = new InvoiceInput
            {
                Name = "DEMO SQL smoke " + Guid.NewGuid().ToString("N"), CustomerCode = "DEMO-SQL", CustomerName = "DEMO SQL customer",
                CustomerDimension = "DEMO", InvoiceDate = smokeDate, RecipientEmail = "test@example.invalid", ForecastAccepted = true,
                Lines = [new() { JobNumber = "DEMO-SQL", ResourceCode = 123, Description = "DEMO SQL service", Quantity = 2, UnitPrice = 10000 }]
            };
            var draftSetId = Guid.NewGuid();
            var draft = await service.StageAttachment(draftSetId, "DEMO-SQL-evidence.txt", "text/plain", "BR-05 dev2 draft"u8.ToArray(), ct);
            var invoice = await billing.Create(new CreateInvoiceRequest(input, [draft.Id]), ct); id = invoice.Id;
            createdIds.Add(id);
            var attached = (await service.Attachments(id, ct)).Single();
            if (attached.FileName != "DEMO-SQL-evidence.txt" || (await service.AttachmentDrafts(draftSetId, ct)).Count != 0)
                throw new InvalidOperationException("Pre-save attachment claim mismatch.");
            input.Name = "DEMO SQL similar " + Guid.NewGuid().ToString("N");
            if (!(await billing.Similar(input, null, ct)).Similar) throw new InvalidOperationException("Legacy similar-invoice key mismatch.");
            await service.SaveMaster(null, new(new MasterDataInput { Kind=MasterDataKind.Job, Company=input.Company, Code="DEMO-SQL", Name="DEMO SQL job", ManagerId="smoke-manager", ManagerName="DEMO manager" },0),ct);
            if (invoice.Number <= 0 || invoice.Totals.Gross != 25400) throw new InvalidOperationException("Identity or calculation mismatch.");
            if (await db.Invoices.Where(x => x.Id == id).Select(x => x.CalculationVersion).SingleAsync(ct) != InvoicePolicy.CalculationVersion)
                throw new InvalidOperationException("Calculation version was not persisted.");
            db.ChangeTracker.Clear();
            invoice = await billing.Get(id, ct);
            if (invoice.Input.Lines.Count != 1 || invoice.Input.CustomerCode != "DEMO-SQL") throw new InvalidOperationException("SQL round-trip mismatch.");
            var listed = await billing.List("DEMO SQL smoke", null, 1, 100, ct);
            if (!listed.Items.Single(x=>x.Id==id).Responsibles!.Any(x=>x.Id=="smoke-manager")) throw new InvalidOperationException("SQL job responsibility mapping failed.");
            var restricted = new EfBillingStore(db, new SmokeUser("refactoring-smoke-no-access", UserRole.Assistant));
            if (await restricted.FindInvoice(id, ct) != null) throw new InvalidOperationException("Job visibility did not restrict the invoice.");
            var sharedOptions = new DbContextOptionsBuilder<SqlServerBillingDbContext>().UseSqlServer(db.Database.GetDbConnection()).Options;
            await using (var firstEditor = new SqlServerBillingDbContext(sharedOptions))
            await using (var staleEditor = new SqlServerBillingDbContext(sharedOptions))
            {
                await firstEditor.Database.UseTransactionAsync(transaction.GetDbTransaction(), ct);
                await staleEditor.Database.UseTransactionAsync(transaction.GetDbTransaction(), ct);
                var firstStore = new EfBillingStore(firstEditor, user);
                var staleStore = new EfBillingStore(staleEditor, user);
                var first = (await firstStore.FindInvoice(id, ct))!;
                var stale = (await staleStore.FindInvoice(id, ct))!;
                first.Version++; first.Data.Comment = "First editor saved";
                await firstStore.Save(ct);
                stale.Version++; stale.Data.Comment = "Stale editor must fail";
                var rejected = false;
                try { await staleStore.Save(ct); }
                catch (BusinessException error) when (error.StatusCode == 409) { rejected = true; }
                if (!rejected) throw new InvalidOperationException("SQL optimistic concurrency failed to reject stale data.");
            }
            db.ChangeTracker.Clear(); invoice = await billing.Get(id, ct);
            if (invoice.Input.Comment != "First editor saved") throw new InvalidOperationException("Stale editor overwrote data.");
            Console.WriteLine("Smoke progress: invoice workflow and report...");
            invoice = await billing.Transition(id, new(RequestStatus.Approved, invoice.Version), ct);
            invoice = await billing.Transition(id, new(RequestStatus.Submitted, invoice.Version), ct);
            var batch = await service.Export(new([new(id, invoice.Version)]), ct);
            invoice = await billing.Get(id, ct);
            await service.ImportLedger([new(id, invoice.ExternalId, "DEMO-SQL-DOC", invoice.Version)], ct);
            var report = await billing.Report(smokeDate, smokeDate, ct);
            if (!report.Any(x => x.Id == id)) throw new InvalidOperationException("Completed invoice missing from report.");
            using (var workbook = new ZipArchive(new MemoryStream(await service.ReportSpreadsheet(smokeDate, smokeDate, ct))))
            {
                XNamespace spreadsheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                var cache = XDocument.Load(workbook.GetEntry("xl/pivotCache/pivotCacheDefinition1.xml")!.Open());
                var source = (string?)cache.Descendants(spreadsheet + "worksheetSource").Single().Attribute("ref");
                if (cache.Descendants(spreadsheet + "cacheField").Count() != 32 || source is null || !source.StartsWith("A1:AF", StringComparison.Ordinal))
                    throw new InvalidOperationException("Report Pivot cache or source range mismatch.");
            }
            if ((await service.ExportFile(batch.Id, ct)).Content.Length == 0) throw new InvalidOperationException("Empty export artifact.");
            Console.WriteLine("Smoke progress: report and export passed...");
            invoice = await billing.Get(id, ct);
            var mail = await service.QueueMail(new(id, invoice.Version), ct);
            if (mail.State != DispatchState.Pending) throw new InvalidOperationException("Unexpected dispatch state.");
            var selections = new List<ExportSelection>();
            foreach (var company in new[] { "HU_AAPS", "HU_TSPS" })
            {
                input.Company = company; input.Name = "DEMO SQL multi " + Guid.NewGuid().ToString("N");
                var additional = await billing.Create(input, ct); createdIds.Add(additional.Id);
                additional = await billing.Transition(additional.Id, new(RequestStatus.Approved, additional.Version), ct);
                additional = await billing.Transition(additional.Id, new(RequestStatus.Submitted, additional.Version), ct);
                selections.Add(new(additional.Id, additional.Version));
            }
            var batches = await service.ExportMultiple(new(selections), ct);
            if (batches.Count != 2 || batches.Any(x => x.InvoiceCount != 1)) throw new InvalidOperationException("Multi-company SQL export mismatch.");
            var template = await billing.Create(new InvoiceInput
            {
                Name = "DEMO SQL recurring " + Guid.NewGuid().ToString("N"), CustomerCode = "DEMO-SQL", CustomerName = "DEMO SQL customer",
                Lines = [new() { JobNumber = "DEMO-SQL", Description = "DEMO recurring service", UnitPrice = 100 }]
            }, ct);
            createdIds.Add(template.Id);
            var copyCustomerCode = "COPY-" + Guid.NewGuid().ToString("N");
            await service.SaveMaster(null, new(new MasterDataInput { Kind=MasterDataKind.Customer, Company=template.Input.Company, Code=copyCustomerCode, Name="DEMO refreshed customer", Address="DEMO refreshed address", PaymentTerm="45DAY" },0),ct);
            var copyInput = template.Input;
            copyInput.Name = "DEMO SQL copy " + Guid.NewGuid().ToString("N"); copyInput.CustomerCode = copyCustomerCode;
            copyInput.RecipientName = "DEMO delivery override";
            var copied = await billing.Copy(template.Id, new(copyInput), ct); createdIds.Add(copied.Id);
            if (copied.Input.CustomerName != "DEMO refreshed customer" || copied.Input.PaymentDays != 45 || copied.Input.RecipientName != "DEMO delivery override")
                throw new InvalidOperationException("SQL copy customer refresh mismatch.");
            if ((await billing.Get(template.Id,ct)).Input.CustomerCode == copyCustomerCode) throw new InvalidOperationException("Copy modified original customer.");
            var today = smokeDate;
            Console.WriteLine("Smoke progress: rule generation...");
            var rule = await billing.SaveRule(null, new(new RuleInput { Name = "DEMO SQL rule " + Guid.NewGuid().ToString("N"), TemplateInvoiceId = template.Id, StartDate = today, InvoiceDay = today.Day, CreateDaysBefore = 0 }, 0), ct);
            var generated = await billing.Generate(today, ct); createdIds.AddRange(generated.InvoiceIds);
            if (!generated.InvoiceIds.Any()) throw new InvalidOperationException("SQL generation created no invoice.");
            if ((await billing.Generate(today, ct)).Created != 0) throw new InvalidOperationException("SQL repeated generation created duplicates.");
            var updatedRule = await billing.SaveRule(rule.Id, new(rule.Input, rule.Version, new(false, today.AddMonths(1), "DEMO SQL scheduled disable")), ct);
            if (!updatedRule.HasGeneratedInvoices || updatedRule.EffectiveActive != true || updatedRule.LastStatus?.Active != false)
                throw new InvalidOperationException("SQL scheduled rule state mismatch.");
            var archiveRejected = false;
            try { await service.ArchiveRule(rule.Id, updatedRule.Version, ct); }
            catch (BusinessException error) when (error.StatusCode == 409) { archiveRejected = true; }
            if (!archiveRejected) throw new InvalidOperationException("SQL generated-rule archive restriction failed.");

            var standaloneInput = new RuleInput
            {
                Name = "DEMO SQL standalone rule " + Guid.NewGuid().ToString("N"), StartDate = today,
                InvoiceDay = today.Day, CreateDaysBefore = 0, FixedInvoice = true,
                Invoice = new InvoiceInput
                {
                    Name = "standalone", Company = template.Input.Company, CustomerCode = "DEMO-SQL", CustomerName = "DEMO SQL customer",
                    InvoiceDate = today, Lines = [new() { JobNumber = "DEMO-SQL", Description = "Standalone recurring service", Quantity = 3, UnitPrice = 200 }]
                }
            };
            var standalone = await billing.SaveRule(null, new(standaloneInput, 0), ct);
            if (standalone.Input.TemplateInvoiceId != null || standalone.Input.Invoice?.Lines.Single().Quantity != 3)
                throw new InvalidOperationException("SQL standalone rule round-trip mismatch.");
            var standaloneGeneration = await billing.Generate(today, ct); createdIds.AddRange(standaloneGeneration.InvoiceIds);
            if (!standaloneGeneration.InvoiceIds.Any()) throw new InvalidOperationException("SQL standalone rule generation created no invoice.");
            var standaloneReloaded = await billing.GetRule(standalone.Id, ct);
            if (!standaloneReloaded.HasGeneratedInvoices || standaloneReloaded.GeneratedInvoices is not { Count: > 0 })
                throw new InvalidOperationException("SQL standalone rule generated links missing.");
            var ruleCopy = await billing.CopyRule(standalone.Id, new("DEMO SQL standalone copy " + Guid.NewGuid().ToString("N"), standaloneReloaded.Version), ct);
            if (ruleCopy.Input.Active || ruleCopy.Input.Invoice?.CustomerCode != "DEMO-SQL")
                throw new InvalidOperationException("SQL standalone rule copy mismatch.");
            await service.ArchiveRule(ruleCopy.Id, ruleCopy.Version, ct);

            Console.WriteLine("Smoke progress: reference and external sync...");
            var syncSourceName = "dev2-smoke-" + Guid.NewGuid().ToString("N");
            var syncCode = "DEMO-SYNC-" + Guid.NewGuid().ToString("N");
            var syncScope = new ReferenceSyncScope(MasterDataKind.Resource, "HU_PS");
            var syncSource = new SmokeReferenceSource(new(
                syncSourceName,
                DateTimeOffset.UtcNow,
                [syncScope],
                [new(new MasterDataInput { Kind = MasterDataKind.Resource, Company = "HU_PS", Code = syncCode, Name = "DEMO synced resource" })],
                []));
            var sync = new ReferenceDataSyncService(operations, syncSource, user, TimeProvider.System);
            var insertedSync = await sync.Run(ct);
            if (insertedSync.Run.Status != ReferenceSyncStatus.Succeeded.ToString() || insertedSync.Run.Inserted != 1)
                throw new InvalidOperationException("SQL reference sync insert mismatch.");
            syncSource.Snapshot = syncSource.Snapshot with
            {
                RetrievedAt = DateTimeOffset.UtcNow,
                MasterData = [new(new MasterDataInput { Kind = MasterDataKind.Resource, Company = "HU_PS", Code = syncCode, Name = "DEMO updated resource" })]
            };
            var updatedSync = await sync.Run(ct);
            if (updatedSync.Run.Status != ReferenceSyncStatus.Succeeded.ToString() || updatedSync.Run.Updated != 1)
                throw new InvalidOperationException("SQL reference sync update mismatch.");
            syncSource.Snapshot = syncSource.Snapshot with { RetrievedAt = DateTimeOffset.UtcNow, MasterData = [] };
            var inactiveSync = await sync.Run(ct);
            if (inactiveSync.Run.Status != ReferenceSyncStatus.Succeeded.ToString() || inactiveSync.Run.Inactivated != 1)
                throw new InvalidOperationException("SQL reference sync inactivation mismatch.");
            if ((await service.MasterData(MasterDataKind.Resource, "HU_PS", syncCode, false, ct)).Count != 0 ||
                !(await service.MasterData(MasterDataKind.Resource, "HU_PS", syncCode, true, ct)).Any(x => x.Input.Code == syncCode && !x.Input.Active))
                throw new InvalidOperationException("SQL reference sync active-filter mismatch.");

            var externalInvoice = await billing.Get(selections[0].Id, ct);
            var externalOperation = "dev2-ledger-" + Guid.NewGuid().ToString("N");
            var externalSource = new SmokeExternalSource(new(
                "dev2-integration-smoke", DateTimeOffset.UtcNow,
                [new(externalOperation, externalInvoice.Input.Company, externalInvoice.ExternalId, "DEMO-BR09-DOC", "DEMO-BR09-DOC.pdf", Convert.ToBase64String("%PDF-1.7 dev2 BR09"u8.ToArray()))],
                [new("dev2-plan-" + Guid.NewGuid().ToString("N"), new(externalInvoice.Input.Company, "DEMO-SQL", 777, new(2026, 9, 1), "HUF", 1000, 250))]));
            var externalSync = new ExternalOperationsSyncService(operations, invoices, externalSource, user, TimeProvider.System);
            var externalResult = await externalSync.Run(ct);
            if (externalResult.Run.Status != IntegrationRunStatus.Succeeded.ToString() || externalResult.Run.LedgerCompleted != 1 || externalResult.Run.DocumentsAttached != 1 || externalResult.Run.PlanningUpserted != 1)
                throw new InvalidOperationException("SQL external operations integration mismatch.");
            var importedInvoice = await billing.Get(externalInvoice.Id, ct);
            if (importedInvoice.Status != RequestStatus.Completed || importedInvoice.DocumentNumber != "DEMO-BR09-DOC" || (await service.Attachments(importedInvoice.Id, ct)).Count != 1)
                throw new InvalidOperationException("SQL ledger/PDF import mismatch.");
            var repeatedExternal = await externalSync.Run(ct);
            if (repeatedExternal.Run.LedgerCompleted != 0 || repeatedExternal.Run.DocumentsAttached != 0)
                throw new InvalidOperationException("SQL external operations idempotency mismatch.");
        }
        finally
        {
            await transaction.RollbackAsync(ct);
            db.ChangeTracker.Clear();
        }
        if (await db.Invoices.AnyAsync(x => createdIds.Contains(x.Id), ct)) throw new InvalidOperationException("Smoke data remained after rollback.");
        if (await db.LegacyImportRuns.AnyAsync(x => x.PackageId == legacySmokePackageId, ct)) throw new InvalidOperationException("Legacy import smoke data remained after rollback.");
        Console.WriteLine("SQL Server smoke passed: offline legacy import with preserved identity and rollback, calculation version, round-trip, pre-save attachment claim, similar-invoice warning, visibility, job responsibles, optimistic concurrency, workflow, multi-company export, ledger, 32-column Pivot report, mail preparation, customer refresh on copy, template and standalone rule generation, standalone rule copy, repeatable generation, scheduled rule state, rule archive restriction, reference sync, and idempotent external ledger/PDF/SeniorPlanning load. Test transaction rolled back; no email sent.");
    }
}
