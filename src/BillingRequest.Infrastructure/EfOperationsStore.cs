using BillingRequest.Application;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using Microsoft.EntityFrameworkCore;
namespace BillingRequest.Infrastructure;

public sealed class EfOperationsStore(BillingDbContext db) : IOperationsStore
{
    public Task<MasterDataEntry?> FindMaster(MasterDataKind kind, string company, string code, CancellationToken ct)
        => db.MasterData.AsNoTracking().SingleOrDefaultAsync(x => x.Data.Kind == kind && x.Data.Company == company && x.Data.Code == code, ct);
    public async Task<IReadOnlyList<MasterDataEntry>> Jobs(string company, IReadOnlyList<string> codes, CancellationToken ct)
        => await db.MasterData.AsNoTracking().Where(x => x.Data.Kind == MasterDataKind.Job && x.Data.Company == company && codes.Contains(x.Data.Code)).ToListAsync(ct);
    public async Task<IReadOnlyList<MasterDataEntry>> MasterData(MasterDataKind? kind, string? company, string? search, bool includeInactive, int limit, CancellationToken ct)
    {
        var query = db.MasterData.AsNoTracking();
        if (kind != null) query = query.Where(x => x.Data.Kind == kind);
        if (!string.IsNullOrWhiteSpace(company)) query = query.Where(x => x.Data.Company == company);
        if (!includeInactive) query = query.Where(x => x.Data.Active);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Data.Name.Contains(search) || x.Data.Code.Contains(search));
        return await query.OrderBy(x => x.Data.Name).Take(limit).ToListAsync(ct);
    }
    public Task<MasterDataEntry?> FindMaster(Guid id, CancellationToken ct) => db.MasterData.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<IReadOnlyList<ExchangeRate>> Rates(string company, CancellationToken ct) => await db.ExchangeRates.Where(x => x.Company == company).ToListAsync(ct);
    public async Task<IReadOnlyList<InvoiceAttachment>> Attachments(int invoiceId, CancellationToken ct) => await db.Attachments.Where(x => x.InvoiceId == invoiceId).Select(x => new InvoiceAttachment { Id = x.Id, InvoiceId = x.InvoiceId, FileName = x.FileName, ContentType = x.ContentType, Sha256 = x.Sha256, UploadedAt = x.UploadedAt, Length = x.Length, SourceSystem = x.SourceSystem, ExternalOperationId = x.ExternalOperationId }).ToListAsync(ct);
    public async Task<IReadOnlyDictionary<int, int>> AttachmentCounts(IReadOnlyList<int> invoiceIds, CancellationToken ct)
        => await db.Attachments.AsNoTracking().Where(x => invoiceIds.Contains(x.InvoiceId)).GroupBy(x => x.InvoiceId).ToDictionaryAsync(x => x.Key, x => x.Count(), ct);
    public Task<InvoiceAttachment?> Attachment(Guid id, CancellationToken ct) => db.Attachments.FirstOrDefaultAsync(x => x.Id == id, ct);
    public Task<InvoiceAttachment?> ImportedAttachment(string sourceSystem, string operationId, CancellationToken ct) => db.Attachments.FirstOrDefaultAsync(x => x.SourceSystem == sourceSystem && x.ExternalOperationId == operationId, ct);
    public void RemoveAttachment(InvoiceAttachment attachment) => db.Attachments.Remove(attachment);
    public async Task<IReadOnlyList<AttachmentDraft>> AttachmentDrafts(string owner, Guid setId, CancellationToken ct)
        => (await db.AttachmentDrafts.Where(x => x.Owner == owner && x.SetId == setId).ToListAsync(ct)).OrderBy(x => x.CreatedAt).ToArray();
    public Task<AttachmentDraft?> AttachmentDraft(Guid id, string owner, CancellationToken ct)
        => db.AttachmentDrafts.FirstOrDefaultAsync(x => x.Id == id && x.Owner == owner, ct);
    public async Task<IReadOnlyList<AttachmentDraft>> ClaimAttachmentDrafts(IReadOnlyList<Guid> ids, string owner, DateTimeOffset now, CancellationToken ct)
    {
        // SQLite cannot compare DateTimeOffset values in SQL. Keep ownership and id
        // filtering server-side, then apply the expiry rule consistently in memory.
        var drafts = await db.AttachmentDrafts.Where(x => ids.Contains(x.Id) && x.Owner == owner).ToListAsync(ct);
        return drafts.Where(x => x.ExpiresAt > now).ToArray();
    }
    public async Task RemoveExpiredAttachmentDrafts(DateTimeOffset now, CancellationToken ct)
    {
        // The draft table is bounded by the per-user upload limit and 24-hour TTL.
        // Loading it also keeps the provider-neutral store usable with SQLite tests.
        var expired = (await db.AttachmentDrafts.ToListAsync(ct)).Where(x => x.ExpiresAt <= now).ToArray();
        if (expired.Length == 0) return;
        db.AttachmentDrafts.RemoveRange(expired);
        await db.SaveChangesAsync(ct);
    }
    public void RemoveAttachmentDraft(AttachmentDraft draft) => db.AttachmentDrafts.Remove(draft);
    public async Task<IReadOnlyList<RuleAuditEntry>> RuleHistory(int id, CancellationToken ct) => await db.RuleHistory.Where(x => x.RuleId == id).ToListAsync(ct);
    public async Task<IReadOnlyList<RuleStatusEntry>> RuleStatuses(int id, CancellationToken ct) => await db.RuleStatuses.Where(x => x.RuleId == id).OrderBy(x => x.Sequence).ToListAsync(ct);
    public async Task<IReadOnlyList<RuleStatusEntry>> RuleStatuses(IReadOnlyList<int> ids, CancellationToken ct) => await db.RuleStatuses.AsNoTracking().Where(x => ids.Contains(x.RuleId)).OrderBy(x => x.Sequence).ToListAsync(ct);
    public async Task<IReadOnlyList<ExportBatch>> Exports(CancellationToken ct) => await db.ExportBatches.Select(x => new ExportBatch { Id = x.Id, FileName = x.FileName, CreatedAt = x.CreatedAt, InvoiceCount = x.InvoiceCount, Sha256 = x.Sha256 }).ToListAsync(ct);
    public Task<ExportBatch?> Export(Guid id, CancellationToken ct) => db.ExportBatches.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<IReadOnlyList<DispatchMessage>> Dispatches(CancellationToken ct) => await db.DispatchMessages.ToListAsync(ct);
    public async Task<IReadOnlyList<PlanningForecast>> Forecasts(string company, CancellationToken ct) => await db.Forecasts.Where(x => x.Data.Company == company).ToListAsync(ct);
    public Task<PlanningForecast?> ForecastByExternalOperation(string sourceSystem, string operationId, CancellationToken ct) => db.Forecasts.FirstOrDefaultAsync(x => x.SourceSystem == sourceSystem && x.ExternalOperationId == operationId, ct);
    public async Task<IReadOnlyList<JobAccess>> Access(CancellationToken ct) => await db.JobAccess.ToListAsync(ct);
    public async Task<IReadOnlyList<MasterDataEntry>> MasterForSync(CancellationToken ct) => await db.MasterData.ToListAsync(ct);
    public async Task<IReadOnlyList<ReferenceSyncRun>> SyncRuns(int count, CancellationToken ct) => (await db.ReferenceSyncRuns.ToListAsync(ct)).OrderByDescending(x => x.StartedAt).Take(count).ToArray();
    public Task<ReferenceSyncRun?> SyncRun(Guid id, CancellationToken ct) => db.ReferenceSyncRuns.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<IReadOnlyList<ReferenceSyncError>> SyncErrors(Guid runId, CancellationToken ct) => await db.ReferenceSyncErrors.Where(x => x.RunId == runId).OrderBy(x => x.Scope).ThenBy(x => x.SourceKey).ToListAsync(ct);
    public async Task<IReadOnlyList<IntegrationRun>> IntegrationRuns(int count, CancellationToken ct) => (await db.IntegrationRuns.ToListAsync(ct)).OrderByDescending(x => x.StartedAt).Take(count).ToArray();
    public Task<IntegrationRun?> IntegrationRun(Guid id, CancellationToken ct) => db.IntegrationRuns.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<IReadOnlyList<IntegrationError>> IntegrationErrors(Guid runId, CancellationToken ct) => await db.IntegrationErrors.Where(x => x.RunId == runId).OrderBy(x => x.Area).ThenBy(x => x.OperationId).ToListAsync(ct);
    public void Add<T>(T entity) where T : class => db.Add(entity);
    public async Task Save(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new BusinessException("Az adat időközben módosult. Töltsd újra.", 409); }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteErrorCode: 19 } or Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 }) { throw new BusinessException("Ütköző adatok vagy ismételt művelet.", 409); }
    }
}
