using BillingRequest.Domain;
using BillingRequest.Contracts;
namespace BillingRequest.Application;

public interface IOperationsStore
{
    Task<MasterDataEntry?> FindMaster(MasterDataKind kind, string company, string code, CancellationToken ct);
    Task<IReadOnlyList<MasterDataEntry>> Jobs(string company, IReadOnlyList<string> codes, CancellationToken ct);
    Task<IReadOnlyList<MasterDataEntry>> MasterData(MasterDataKind? kind, string? company, string? search, bool includeInactive, int limit, CancellationToken ct);
    Task<MasterDataEntry?> FindMaster(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ExchangeRate>> Rates(string company, CancellationToken ct);
    Task<IReadOnlyList<InvoiceAttachment>> Attachments(int invoiceId, CancellationToken ct);
    Task<IReadOnlyDictionary<int, int>> AttachmentCounts(IReadOnlyList<int> invoiceIds, CancellationToken ct);
    Task<InvoiceAttachment?> Attachment(Guid id, CancellationToken ct);
    Task<InvoiceAttachment?> ImportedAttachment(string sourceSystem, string operationId, CancellationToken ct);
    void RemoveAttachment(InvoiceAttachment attachment);
    Task<IReadOnlyList<AttachmentDraft>> AttachmentDrafts(string owner, Guid setId, CancellationToken ct);
    Task<AttachmentDraft?> AttachmentDraft(Guid id, string owner, CancellationToken ct);
    Task<IReadOnlyList<AttachmentDraft>> ClaimAttachmentDrafts(IReadOnlyList<Guid> ids, string owner, DateTimeOffset now, CancellationToken ct);
    Task RemoveExpiredAttachmentDrafts(DateTimeOffset now, CancellationToken ct);
    void RemoveAttachmentDraft(AttachmentDraft draft);
    Task<IReadOnlyList<RuleAuditEntry>> RuleHistory(int id, CancellationToken ct);
    Task<IReadOnlyList<RuleStatusEntry>> RuleStatuses(int id, CancellationToken ct);
    Task<IReadOnlyList<RuleStatusEntry>> RuleStatuses(IReadOnlyList<int> ids, CancellationToken ct);
    Task<IReadOnlyList<ExportBatch>> Exports(CancellationToken ct);
    Task<ExportBatch?> Export(Guid id, CancellationToken ct);
    Task<IReadOnlyList<DispatchMessage>> Dispatches(CancellationToken ct);
    Task<IReadOnlyList<PlanningForecast>> Forecasts(string company, CancellationToken ct);
    Task<PlanningForecast?> ForecastByExternalOperation(string sourceSystem, string operationId, CancellationToken ct);
    Task<IReadOnlyList<JobAccess>> Access(CancellationToken ct);
    Task<IReadOnlyList<MasterDataEntry>> MasterForSync(CancellationToken ct);
    Task<IReadOnlyList<ReferenceSyncRun>> SyncRuns(int count, CancellationToken ct);
    Task<ReferenceSyncRun?> SyncRun(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ReferenceSyncError>> SyncErrors(Guid runId, CancellationToken ct);
    Task<IReadOnlyList<IntegrationRun>> IntegrationRuns(int count, CancellationToken ct);
    Task<IntegrationRun?> IntegrationRun(Guid id, CancellationToken ct);
    Task<IReadOnlyList<IntegrationError>> IntegrationErrors(Guid runId, CancellationToken ct);
    void Add<T>(T entity) where T : class;
    Task Save(CancellationToken ct);
}
public sealed record InvoiceDocument(string FileName, string ContentType, byte[] Content);
public interface IInvoiceDocumentSource
{
    Task<InvoiceDocument?> Fetch(string company, string documentNumber, CancellationToken ct);
}
public interface IReferenceDataSource
{
    Task<ReferenceDataSnapshot> Fetch(CancellationToken ct);
}
public interface IExternalOperationsSource
{
    Task<ExternalOperationsSnapshot> Fetch(IReadOnlyList<ExternalLedgerCandidate> candidates, CancellationToken ct);
}
public sealed record SeniorPlanningSourceRow(string JobNumber, string JobName, int ResourceCode, string ResourceName, DateOnly Month, decimal Amount, bool Actual);
public sealed record SeniorPlanningCurrencyRate(string Currency, DateOnly From, decimal HufPerUnit);
public sealed record SeniorPlanningSourceSnapshot(IReadOnlyList<SeniorPlanningSourceRow> Rows, IReadOnlyList<SeniorPlanningCurrencyRate> Rates);
public interface ISeniorPlanningSource
{
    Task<SeniorPlanningSourceSnapshot> Read(IReadOnlyList<string> jobNumbers, DateOnly from, DateOnly to, string currency, CancellationToken ct);
}
