using System.ComponentModel.DataAnnotations;
namespace BillingRequest.Contracts;

public enum MasterDataKind { Customer, Job, Resource, PaymentTerm, VatCode, Unit, Country, Budget, ZipCode }
public sealed class MasterDataInput
{
    public MasterDataKind Kind { get; set; }
    [Required, StringLength(150)] public string Company { get; set; } = "HU_PS";
    [Required, StringLength(100)] public string Code { get; set; } = "";
    [Required, StringLength(250)] public string Name { get; set; } = "";
    [StringLength(500)] public string Address { get; set; } = "";
    [StringLength(150)] public string CustomerCode { get; set; } = "";
    [StringLength(50)] public string JobCategory { get; set; } = "";
    [StringLength(50)] public string VatNumber { get; set; } = "";
    [StringLength(50)] public string EuVatNumber { get; set; } = "";
    [StringLength(20)] public string PostCode { get; set; } = "";
    [StringLength(10)] public string LanguageCode { get; set; } = "";
    [StringLength(50)] public string VatPostingGroup { get; set; } = "";
    [StringLength(50)] public string CustomerDimension { get; set; } = "";
    [StringLength(50)] public string PaymentTerm { get; set; } = "";
    public decimal? NumericValue { get; set; }
    public bool Active { get; set; } = true;
    [StringLength(200)] public string ManagerId { get; set; } = "";
    [StringLength(250)] public string ManagerName { get; set; } = "";
    [StringLength(200)] public string RegionalManagerId { get; set; } = "";
    [StringLength(250)] public string RegionalManagerName { get; set; } = "";
    [StringLength(200)] public string SeniorId { get; set; } = "";
    [StringLength(250)] public string SeniorName { get; set; } = "";
    [StringLength(200)] public string InvoiceResponsibleId { get; set; } = "";
    [StringLength(250)] public string InvoiceResponsibleName { get; set; } = "";
}
public sealed record ResponsiblePerson(string Id, string Name);
public sealed record MasterDataDto(Guid Id, long Version, MasterDataInput Input);
public sealed record SaveMasterData(MasterDataInput Input, long Version);
public sealed record ExchangeRateInput(string Company, string Currency, DateOnly Date, decimal HufPerUnit);
public sealed record ExchangeRateDto(Guid Id, string Company, string Currency, DateOnly Date, decimal HufPerUnit);
public sealed record CurrencyQuote(string From, string To, DateOnly AsOf, decimal Rate);
public sealed record ReferenceSyncScope(MasterDataKind Kind, string Company);
public sealed record ReferenceMasterRow(MasterDataInput Input, DateTimeOffset? ModifiedAt = null);
public sealed record ReferenceRateRow(string Company, string Currency, DateOnly Date, decimal HufPerUnit);
public sealed record ReferenceDataSnapshot(string SourceSystem, DateTimeOffset RetrievedAt, IReadOnlyList<ReferenceSyncScope> CompleteScopes, IReadOnlyList<ReferenceMasterRow> MasterData, IReadOnlyList<ReferenceRateRow> ExchangeRates);
public sealed record ReferenceSyncRunDto(Guid Id, string SourceSystem, string Status, DateTimeOffset StartedAt, DateTimeOffset? CompletedAt, int Inserted, int Updated, int Inactivated, int Unchanged, int Errors, string Message);
public sealed record ReferenceSyncErrorDto(string Scope, string SourceKey, string Message);
public sealed record ReferenceSyncDetails(ReferenceSyncRunDto Run, IReadOnlyList<ReferenceSyncErrorDto> Errors);
public sealed record AttachmentDto(Guid Id, string FileName, string ContentType, long Length, string Sha256, DateTimeOffset UploadedAt);
public sealed record AttachmentDraftDto(Guid Id, Guid SetId, string FileName, string ContentType, long Length, string Sha256, DateTimeOffset ExpiresAt);
public sealed record RuleAuditDto(DateTimeOffset At, string Actor, string Action, string Snapshot);
public sealed record RuleStateChange(long Version, bool Active, DateOnly EffectiveFrom, string Reason);
public sealed record RuleStatusDto(bool Active, DateOnly EffectiveFrom, string Reason);
public sealed record ExportRequest(IReadOnlyList<ExportSelection> Invoices, string Format = "xlsx");
public sealed record ExportSelection(int Id, long Version);
public sealed record ReExportSelection(int Id, long Version, bool ReExport, string Reason);
public sealed record ReExportRequest(Guid BatchId, IReadOnlyList<ReExportSelection> Invoices, string Format);
public sealed record ReExportRow(int Id, long Version, long Number, string ExternalId, string CustomerCode, string CustomerName);
public sealed record ExportBatchDto(Guid Id, string FileName, DateTimeOffset CreatedAt, int InvoiceCount, string Sha256);
public sealed record LedgerMatch(int InvoiceId, string ExternalId, string DocumentNumber, long Version);
public sealed record DispatchRequest(int InvoiceId, long Version);
public enum DispatchState { Pending, Sent, Failed, Processing, Uncertain }
public enum DispatchKind { Invoice, RevertNotification }
public sealed record DispatchDto(Guid Id, int InvoiceId, string Recipient, DispatchState State, int Attempts, string? LastError, DateTimeOffset CreatedAt,
    DispatchKind Kind = DispatchKind.Invoice, DateTimeOffset? NextAttemptAt = null, string? ProviderMessageId = null, long Version = 0);
public sealed record DispatchReconciliation(long Version, bool Delivered, string Reason, string? ProviderMessageId = null);
public sealed record ForecastInput(string Company, string JobNumber, int ResourceCode, DateOnly Month, string Currency, decimal Amount, decimal ActualAmount);
public sealed record ForecastDto(Guid Id, ForecastInput Input);
public sealed record ForecastSummary(string JobNumber, int ResourceCode, string Currency, decimal Planned, decimal Actual, decimal Remaining);
public sealed record ForecastPeriod(DateOnly Month, decimal Budget, decimal Actual, decimal Remaining, decimal? AchievementPercent);
public sealed record ForecastSeries(string JobNumber, int ResourceCode, string Currency, decimal Budget, decimal Actual, decimal Remaining, decimal? AchievementPercent, IReadOnlyList<ForecastPeriod> Periods);
public sealed record ForecastReport(string Company, DateOnly From, DateOnly To, IReadOnlyList<ForecastSeries> Series);
public sealed class SeniorPlanningRequest
{
    public string Company { get; set; } = "HU_PS";
    public string Currency { get; set; } = "HUF";
    public bool PeriodicSettlement { get; set; }
    public DateOnly InvoiceDate { get; set; }
    public DateOnly? PeriodStart { get; set; }
    public DateOnly? PeriodEnd { get; set; }
    public List<SeniorPlanningInvoiceLine> Lines { get; set; } = [];
}
public sealed record SeniorPlanningInvoiceLine(string JobNumber, int ResourceCode, decimal InvoiceAmount);
public sealed record SeniorPlanningColumn(string Group, string Period, string Type);
public sealed record SeniorPlanningRow(string JobNumber, string JobName, int ResourceCode, string ResourceName, IReadOnlyList<decimal> Values);
public sealed record SeniorPlanningReport(string Currency, IReadOnlyList<SeniorPlanningColumn> Columns, IReadOnlyList<SeniorPlanningRow> Rows);
public sealed record ExternalLedgerRow(string OperationId, string Company, string ExternalId, string DocumentNumber, string? PdfFileName = null, string? PdfBase64 = null, DateTimeOffset? ModifiedAt = null);
public sealed record ExternalLedgerCandidate(string Company, string ExternalId);
public sealed record ExternalPlanningRow(string OperationId, ForecastInput Input, DateTimeOffset? ModifiedAt = null);
public sealed record ExternalOperationsSnapshot(string SourceSystem, DateTimeOffset RetrievedAt, IReadOnlyList<ExternalLedgerRow> Ledger, IReadOnlyList<ExternalPlanningRow> Planning);
public sealed record IntegrationRunDto(Guid Id, string SourceSystem, string Status, DateTimeOffset StartedAt, DateTimeOffset? CompletedAt, int LedgerCompleted, int DocumentsAttached, int PlanningUpserted, int Unchanged, int Errors, string Message);
public sealed record IntegrationErrorDto(string Area, string OperationId, string Message);
public sealed record IntegrationRunDetails(IntegrationRunDto Run, IReadOnlyList<IntegrationErrorDto> Errors);
public sealed record JobAccessInput(string Subject, string Company, string JobNumber, bool CanEdit);
