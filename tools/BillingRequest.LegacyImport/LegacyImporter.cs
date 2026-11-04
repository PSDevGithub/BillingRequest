using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BillingRequest.LegacyImport;

public sealed class LegacyImporter(BillingDbContext db)
{
    public async Task<LegacyImportResult> ImportAsync(LegacyImportPackage package, string packageHash, CancellationToken cancellationToken = default)
    {
        var validation = LegacyPackageValidator.Validate(package);
        if (!validation.IsValid) throw new InvalidDataException(string.Join(Environment.NewLine, validation.Errors));

        var previousRuns = await db.LegacyImportRuns.Where(x => x.PackageId == package.PackageId && x.Status == LegacyImportStatus.Succeeded)
            .Select(x => new { x.PackageHash, x.CompletedAt }).ToListAsync(cancellationToken);
        var previousHash = previousRuns.OrderByDescending(x => x.CompletedAt).Select(x => x.PackageHash).FirstOrDefault();
        if (previousHash is not null && !previousHash.Equals(packageHash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Azonos packageId eltérő tartalommal nem importálható.");

        var run = new LegacyImportRun { PackageId = package.PackageId, PackageHash = packageHash, Status = LegacyImportStatus.Running, StartedAt = DateTimeOffset.UtcNow, Checkpoint = "validated" };
        db.LegacyImportRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);

        if (previousHash is not null)
        {
            var mapped = await db.LegacyImportMappings.CountAsync(x => x.PackageId == package.PackageId, cancellationToken);
            var expected = MappingCount(package);
            if (mapped != expected)
            {
                run.Status = LegacyImportStatus.Failed; run.CompletedAt = DateTimeOffset.UtcNow; run.Errors = 1; run.Message = $"A korábbi import leképezése hiányos: {mapped}/{expected}.";
                db.LegacyImportErrors.Add(new LegacyImportError { RunId = run.Id, EntityType = "package", LegacyId = package.PackageId, Message = run.Message });
                await db.SaveChangesAsync(cancellationToken);
                throw new InvalidOperationException(run.Message);
            }
            run.Status = LegacyImportStatus.Succeeded; run.CompletedAt = DateTimeOffset.UtcNow; run.Checkpoint = "complete"; run.Unchanged = mapped; run.Message = "A változatlan csomag már teljesen importálva van.";
            await db.SaveChangesAsync(cancellationToken);
            return new(run.Id, 0, mapped, validation.Source, await TargetReportAsync(package.PackageId, cancellationToken));
        }

        IDbContextTransaction? ownedTransaction = null;
        try
        {
            if (db.Database.CurrentTransaction is null) ownedTransaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var existing = await db.LegacyImportMappings.Where(x => x.PackageId == package.PackageId).ToDictionaryAsync(x => (x.EntityType + "\0" + x.LegacyId), cancellationToken);
            var ids = BuildIds(package, existing);
            var invoiceIds = package.Invoices.ToDictionary(x => x.LegacyId, x => LegacyIdentity(x.Number, "invoice", x.LegacyId), StringComparer.Ordinal);
            var ruleIds = package.Rules.ToDictionary(x => x.LegacyId, x => LegacyIdentity(x.Number, "rule", x.LegacyId), StringComparer.Ordinal);
            var imported = 0;
            var unchanged = 0;

            bool AddMap(string type, string legacyId, Guid targetId, object row)
            {
                var key = type + "\0" + legacyId;
                var hash = LegacyPackageCodec.HashRow(row);
                if (existing.TryGetValue(key, out var mapping))
                {
                    if (!mapping.SourceHash.Equals(hash, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException($"Megváltozott korábban importált rekord: {type}/{legacyId}.");
                    unchanged++;
                    return false;
                }
                db.LegacyImportMappings.Add(new LegacyImportMapping { RunId = run.Id, PackageId = package.PackageId, EntityType = type, LegacyId = legacyId, TargetId = targetId, SourceHash = hash, ImportedAt = DateTimeOffset.UtcNow });
                imported++;
                return true;
            }
            bool AddNumericMap(string type, string legacyId, int targetId, object row)
            {
                var key = type + "\0" + legacyId;
                var hash = LegacyPackageCodec.HashRow(row);
                if (existing.TryGetValue(key, out var mapping))
                {
                    if (!mapping.SourceHash.Equals(hash, StringComparison.OrdinalIgnoreCase) || mapping.TargetLegacyId != targetId)
                        throw new InvalidOperationException($"Megváltozott korábban importált rekord: {type}/{legacyId}.");
                    unchanged++;
                    return false;
                }
                db.LegacyImportMappings.Add(new LegacyImportMapping { RunId = run.Id, PackageId = package.PackageId, EntityType = type, LegacyId = legacyId, TargetId = Guid.Empty, TargetLegacyId = targetId, SourceHash = hash, ImportedAt = DateTimeOffset.UtcNow });
                imported++;
                return true;
            }

            foreach (var row in package.MasterData)
                if (AddMap("masterData", row.LegacyId, ids[Key("masterData", row.LegacyId)], row)) db.MasterData.Add(new MasterDataEntry { Id = ids[Key("masterData", row.LegacyId)], Version = row.Version, Data = row.Input, SourceSystem = "LegacyBillingRequest", SourceHash = LegacyPackageCodec.HashRow(row), SourceModifiedAt = row.SourceModifiedAt, LastSyncedAt = run.StartedAt });
            foreach (var row in package.ExchangeRates)
                if (AddMap("exchangeRate", row.LegacyId, ids[Key("exchangeRate", row.LegacyId)], row)) db.ExchangeRates.Add(new ExchangeRate { Id = ids[Key("exchangeRate", row.LegacyId)], Company = row.Company, Currency = row.Currency, Date = row.Date, HufPerUnit = row.HufPerUnit, SourceSystem = "LegacyBillingRequest", LastSyncedAt = run.StartedAt });
            foreach (var row in package.JobAccess)
                if (AddMap("jobAccess", row.LegacyId, ids[Key("jobAccess", row.LegacyId)], row)) db.JobAccess.Add(new JobAccess { Id = ids[Key("jobAccess", row.LegacyId)], Subject = row.Subject, Company = row.Company, JobNumber = row.JobNumber, CanEdit = row.CanEdit });
            foreach (var row in package.ExportBatches)
                if (AddMap("exportBatch", row.LegacyId, ids[Key("exportBatch", row.LegacyId)], row))
                {
                    var content = Convert.FromBase64String(row.Base64Content);
                    db.ExportBatches.Add(new ExportBatch { Id = ids[Key("exportBatch", row.LegacyId)], FileName = row.FileName, CreatedAt = row.CreatedAt, Actor = row.Actor, InvoiceCount = row.InvoiceCount, Sha256 = row.Sha256.ToUpperInvariant(), Content = content });
                }
            await db.SaveChangesAsync(cancellationToken);
            run.Checkpoint = "reference-and-exports";

            foreach (var row in package.Invoices)
            {
                var id = invoiceIds[row.LegacyId];
                if (!AddNumericMap("invoice", row.LegacyId, id, row)) continue;
                db.Invoices.Add(new Invoice { Id = id, Version = row.Version, Name = row.Input.Name, CustomerName = row.Input.CustomerName, CustomerCode = row.Input.CustomerCode, Company = row.Input.Company, InvoiceDate = row.Input.InvoiceDate, PerformanceDate = row.Totals.PerformanceDate, Currency = row.Input.Currency, Status = row.Status, Archived = row.Archived, SendByPost = row.Input.SendByPost, Posted = row.Posted, Data = row.Input, Totals = row.Totals, CalculationVersion = row.CalculationVersion, CreatedBy = row.CreatedBy, ExternalId = row.ExternalId, DocumentNumber = row.DocumentNumber, FormType = row.FormType, OriginalInvoiceNumber = row.OriginalInvoiceNumber, InvoiceReceivedByCustomer = row.InvoiceReceivedByCustomer, ReasonOfModification = row.ReasonOfModification, ExportBatchId = row.ExportBatchLegacyId is { Length: > 0 } exportId ? ids[Key("exportBatch", exportId)] : null, GenerationKey = "legacy:" + package.PackageId + ":" + row.LegacyId });
            }
            await SaveWithIdentityInsertAsync("Invoices", cancellationToken);
            foreach(var row in package.Corrections)
            {
                var originalId=invoiceIds[row.OriginalInvoiceLegacyId];var stornoId=invoiceIds[row.StornoInvoiceLegacyId];var newId=row.NewInvoiceLegacyId is {Length:>0} value?invoiceIds[value]:(int?)null;
                if(!await db.InvoiceCorrections.AnyAsync(x=>x.OriginalInvoiceId==originalId||x.StornoInvoiceId==stornoId,cancellationToken))
                    db.InvoiceCorrections.Add(new InvoiceCorrection{OriginalInvoiceId=originalId,StornoInvoiceId=stornoId,NewInvoiceId=newId});
            }
            await db.SaveChangesAsync(cancellationToken);
            foreach (var row in package.Rules)
            {
                var id = ruleIds[row.LegacyId];
                if (!AddNumericMap("rule", row.LegacyId, id, row)) continue;
                db.Rules.Add(new BillingRule { Id = id, Version = row.Version, Name = row.Name, Company = row.Company, CreatedBy = row.CreatedBy, Data = row.Input, Archived = row.Archived });
            }
            await SaveWithIdentityInsertAsync("Rules", cancellationToken);
            run.Checkpoint = "core";

            foreach (var row in package.Invoices)
            {
                var invoiceId = invoiceIds[row.LegacyId];
                if (row.RuleLegacyId is { Length: > 0 }) (await db.Invoices.FindAsync([invoiceId], cancellationToken))!.RuleId = ruleIds[row.RuleLegacyId];
                foreach (var history in row.History)
                {
                    var id = ids[Key("invoiceAudit", row.LegacyId + "/" + history.LegacyId)];
                    if (AddMap("invoiceAudit", row.LegacyId + "/" + history.LegacyId, id, history)) db.Set<AuditEntry>().Add(new AuditEntry { Id = id, InvoiceId = invoiceId, At = history.At, Actor = history.Actor, Action = "Legacy:" + history.Action, Description = history.Description, Snapshot = history.Snapshot });
                }
                foreach (var attachment in row.Attachments)
                {
                    var id = ids[Key("attachment", row.LegacyId + "/" + attachment.LegacyId)];
                    if (AddMap("attachment", row.LegacyId + "/" + attachment.LegacyId, id, attachment))
                    {
                        var content = Convert.FromBase64String(attachment.Base64Content);
                        db.Attachments.Add(new InvoiceAttachment { Id = id, InvoiceId = invoiceId, FileName = attachment.FileName, ContentType = attachment.ContentType, Content = content, Length = content.LongLength, Sha256 = attachment.Sha256.ToUpperInvariant(), UploadedAt = attachment.UploadedAt, UploadedBy = attachment.UploadedBy, SourceSystem = "LegacyBillingRequest", ExternalOperationId = package.PackageId + ":attachment:" + attachment.LegacyId });
                    }
                }
                foreach (var dispatch in row.Dispatches)
                {
                    var id = ids[Key("dispatch", row.LegacyId + "/" + dispatch.LegacyId)];
                    if (AddMap("dispatch", row.LegacyId + "/" + dispatch.LegacyId, id, dispatch)) db.DispatchMessages.Add(new DispatchMessage { Id = id, InvoiceId = invoiceId, Recipient = dispatch.Recipient, Subject = dispatch.Subject, Body = dispatch.Body, Kind = dispatch.Kind, IdempotencyKey = "legacy-import:" + package.PackageId + ":" + dispatch.LegacyId, State = DispatchState.Sent, Attempts = dispatch.Attempts, CreatedAt = dispatch.CreatedAt, LastAttemptAt = dispatch.SentAt, ProviderMessageId = dispatch.ProviderMessageId, SentAt = dispatch.SentAt, Version = 1 });
                }
            }
            foreach (var row in package.Rules)
            {
                var ruleId = ruleIds[row.LegacyId];
                var rule = await db.Rules.FindAsync([ruleId], cancellationToken);
                if (row.TemplateInvoiceLegacyId is { Length: > 0 }) rule!.TemplateInvoiceId = invoiceIds[row.TemplateInvoiceLegacyId];
                foreach (var history in row.History)
                {
                    var id = ids[Key("ruleAudit", row.LegacyId + "/" + history.LegacyId)];
                    if (AddMap("ruleAudit", row.LegacyId + "/" + history.LegacyId, id, history)) db.RuleHistory.Add(new RuleAuditEntry { Id = id, RuleId = ruleId, At = history.At, Actor = history.Actor, Action = "Legacy:" + history.Action, Snapshot = history.Snapshot });
                }
                foreach (var status in row.Statuses)
                {
                    var id = ids[Key("ruleStatus", row.LegacyId + "/" + status.LegacyId)];
                    if (AddMap("ruleStatus", row.LegacyId + "/" + status.LegacyId, id, status)) db.RuleStatuses.Add(new RuleStatusEntry { Id = id, RuleId = ruleId, Active = status.Active, EffectiveFrom = status.EffectiveFrom, Sequence = status.Sequence, Reason = "Legacy: " + status.Reason });
                }
                foreach(var jobRow in row.Jobs)
                {
                    var jobKey=row.LegacyId+"/"+jobRow.LegacyId; var jobId=ids[Key("ruleJob",jobKey)];
                    if(AddMap("ruleJob",jobKey,jobId,jobRow)) db.RuleJobs.Add(new RuleJob{Id=jobId,RuleId=ruleId,JobNumber=jobRow.JobNumber,LegacyJobId=jobRow.LegacyJobId,Obsolete=jobRow.Obsolete,
                        ValidFrom=jobRow.ValidFrom,ValidTo=jobRow.ValidTo,CreatedAt=jobRow.CreatedAt,ModifiedAt=jobRow.ModifiedAt,CreatedBy=jobRow.CreatedBy,ModifiedBy=jobRow.ModifiedBy});
                    foreach(var history in jobRow.History)
                    {
                        var historyKey=jobKey+"/"+history.LegacyId;var historyId=ids[Key("ruleJobHistory",historyKey)];
                        if(AddMap("ruleJobHistory",historyKey,historyId,history)) db.RuleJobHistory.Add(new RuleJobHistory{Id=historyId,RuleJobId=jobId,RuleId=ruleId,JobNumber=history.JobNumber,
                            Obsolete=history.Obsolete,ValidFrom=history.ValidFrom,ValidTo=history.ValidTo,At=history.At,Actor=history.Actor});
                    }
                }
            }
            run.Checkpoint = "history-and-files";
            await db.SaveChangesAsync(cancellationToken);
            if (ownedTransaction is not null) { await ownedTransaction.CommitAsync(cancellationToken); await ownedTransaction.DisposeAsync(); ownedTransaction = null; }

            run.Status = LegacyImportStatus.Succeeded; run.CompletedAt = DateTimeOffset.UtcNow; run.Checkpoint = "complete"; run.Imported = imported; run.Unchanged = unchanged; run.Message = "Import és egyeztetés sikeres.";
            await db.SaveChangesAsync(cancellationToken);
            var target = await TargetReportAsync(package.PackageId, cancellationToken);
            return new(run.Id, imported, unchanged, validation.Source, target);
        }
        catch (Exception exception)
        {
            var failedCheckpoint = run.Checkpoint;
            if (ownedTransaction is not null) { await ownedTransaction.RollbackAsync(cancellationToken); await ownedTransaction.DisposeAsync(); }
            db.ChangeTracker.Clear();
            var failed = await db.LegacyImportRuns.FindAsync([run.Id], cancellationToken);
            if (failed is not null) { failed.Status = LegacyImportStatus.Failed; failed.CompletedAt = DateTimeOffset.UtcNow; failed.Errors = 1; failed.Checkpoint = failedCheckpoint; failed.Message = exception.Message[..Math.Min(exception.Message.Length, 2000)]; db.LegacyImportErrors.Add(new LegacyImportError { RunId = failed.Id, EntityType = "package", LegacyId = package.PackageId, Message = failed.Message }); await db.SaveChangesAsync(cancellationToken); }
            throw;
        }
    }

    public async Task<LegacyReconciliationReport> TargetReportAsync(string packageId, CancellationToken cancellationToken = default)
    {
        var maps = await db.LegacyImportMappings.Where(x => x.PackageId == packageId).AsNoTracking().ToListAsync(cancellationToken);
        var invoiceIds = maps.Where(x => x.EntityType == "invoice" && x.TargetLegacyId != null).Select(x => x.TargetLegacyId!.Value).ToArray();
        var invoices = await db.Invoices.Where(x => invoiceIds.Contains(x.Id)).AsNoTracking().ToListAsync(cancellationToken);
        var attachmentMaps = maps.Where(x => x.EntityType == "attachment").ToArray();
        var attachmentIds = attachmentMaps.Select(x => x.TargetId).ToArray();
        var attachmentHashes = await db.Attachments.Where(x => attachmentIds.Contains(x.Id)).AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Sha256, cancellationToken);
        var attachmentManifest = LegacyPackageValidator.ManifestHash(attachmentMaps.Select(x => (x.LegacyId, attachmentHashes[x.TargetId])));
        var totals = invoices.GroupBy(x => new { x.Company, x.Status, x.Currency }).OrderBy(x => x.Key.Company).ThenBy(x => x.Key.Status).ThenBy(x => x.Key.Currency)
            .Select(x => new LegacyReconciliationLine(x.Key.Company, x.Key.Status.ToString(), x.Key.Currency, x.Count(), x.Sum(y => y.Totals.Net), x.Sum(y => y.Totals.Vat), x.Sum(y => y.Totals.Gross))).ToArray();
        return new(invoices.Count, maps.Count(x => x.EntityType == "rule"), maps.Count(x => x.EntityType == "masterData"), maps.Count(x => x.EntityType == "exchangeRate"), maps.Count(x => x.EntityType == "jobAccess"), maps.Count(x => x.EntityType == "exportBatch"), attachmentMaps.Length, attachmentManifest, maps.Count(x => x.EntityType == "dispatch"), totals);
    }

    private static Dictionary<string, Guid> BuildIds(LegacyImportPackage package, Dictionary<string, LegacyImportMapping> existing)
    {
        var result = existing.ToDictionary(x => x.Key, x => x.Value.TargetId, StringComparer.Ordinal);
        void Add(string type, string id) => result.TryAdd(Key(type, id), Guid.NewGuid());
        foreach (var x in package.Invoices) { foreach (var y in x.History) Add("invoiceAudit", x.LegacyId + "/" + y.LegacyId); foreach (var y in x.Attachments) Add("attachment", x.LegacyId + "/" + y.LegacyId); foreach (var y in x.Dispatches) Add("dispatch", x.LegacyId + "/" + y.LegacyId); }
        foreach (var x in package.Rules) { foreach (var y in x.History) Add("ruleAudit", x.LegacyId + "/" + y.LegacyId); foreach (var y in x.Statuses) Add("ruleStatus", x.LegacyId + "/" + y.LegacyId); foreach(var y in x.Jobs){Add("ruleJob",x.LegacyId+"/"+y.LegacyId);foreach(var h in y.History)Add("ruleJobHistory",x.LegacyId+"/"+y.LegacyId+"/"+h.LegacyId);} }
        foreach (var x in package.MasterData) Add("masterData", x.LegacyId);
        foreach (var x in package.ExchangeRates) Add("exchangeRate", x.LegacyId);
        foreach (var x in package.JobAccess) Add("jobAccess", x.LegacyId);
        foreach (var x in package.ExportBatches) Add("exportBatch", x.LegacyId);
        return result;
    }
    private static string Key(string type, string id) => type + "\0" + id;
    private static int LegacyIdentity(long number, string type, string legacyId)
    {
        if (number is < 1 or > int.MaxValue)
            throw new InvalidDataException($"A régi {type} azonosító nem fér el SQL Server int típusban: {legacyId}/{number}.");
        return checked((int)number);
    }
    private static int MappingCount(LegacyImportPackage package)
        => package.MasterData.Count + package.ExchangeRates.Count + package.JobAccess.Count + package.ExportBatches.Count + package.Invoices.Count + package.Rules.Count
           + package.Invoices.Sum(x => x.History.Count + x.Attachments.Count + x.Dispatches.Count)
           + package.Rules.Sum(x => x.History.Count + x.Statuses.Count + x.Jobs.Count + x.Jobs.Sum(y=>y.History.Count));

    private async Task SaveWithIdentityInsertAsync(string table, CancellationToken cancellationToken)
    {
        if (!db.Database.IsSqlServer()) { await db.SaveChangesAsync(cancellationToken); return; }
        var (enable, disable) = table switch
        {
            "Invoices" => ("SET IDENTITY_INSERT [dbo].[Invoices] ON", "SET IDENTITY_INSERT [dbo].[Invoices] OFF"),
            "Rules" => ("SET IDENTITY_INSERT [dbo].[Rules] ON", "SET IDENTITY_INSERT [dbo].[Rules] OFF"),
            _ => throw new ArgumentOutOfRangeException(nameof(table))
        };
        await db.Database.ExecuteSqlRawAsync(enable, cancellationToken);
        try { await db.SaveChangesAsync(cancellationToken); }
        finally { await db.Database.ExecuteSqlRawAsync(disable, cancellationToken); }
    }
}
