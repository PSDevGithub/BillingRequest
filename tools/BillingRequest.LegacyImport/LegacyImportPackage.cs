using BillingRequest.Contracts;

namespace BillingRequest.LegacyImport;

public sealed class LegacyImportPackage
{
    public string FormatVersion { get; set; } = "1.0";
    public string PackageId { get; set; } = "";
    public DateTimeOffset ExportedAt { get; set; }
    public string SourceFingerprint { get; set; } = "";
    public List<LegacyInvoiceRow> Invoices { get; set; } = [];
    public List<LegacyRuleRow> Rules { get; set; } = [];
    public List<LegacyMasterDataRow> MasterData { get; set; } = [];
    public List<LegacyExchangeRateRow> ExchangeRates { get; set; } = [];
    public List<LegacyJobAccessRow> JobAccess { get; set; } = [];
    public List<LegacyExportBatchRow> ExportBatches { get; set; } = [];
    public List<LegacyCorrectionRow> Corrections { get; set; } = [];
}

public sealed class LegacyInvoiceRow
{
    public string LegacyId { get; set; } = "";
    public long Number { get; set; }
    public long Version { get; set; } = 1;
    public RequestStatus Status { get; set; } = RequestStatus.Created;
    public bool Archived { get; set; }
    public bool Posted { get; set; }
    public InvoiceInput Input { get; set; } = new();
    public InvoiceCalculation Totals { get; set; } = new(default, default, 0, 0, 0, 0, []);
    public string CalculationVersion { get; set; } = "Legacy";
    public string CreatedBy { get; set; } = "";
    public string ExternalId { get; set; } = "";
    public string DocumentNumber { get; set; } = "";
    public string? RuleLegacyId { get; set; }
    public string? ExportBatchLegacyId { get; set; }
    public InvoiceFormType FormType { get; set; }
    public string OriginalInvoiceNumber { get; set; } = "";
    public bool? InvoiceReceivedByCustomer { get; set; }
    public string ReasonOfModification { get; set; } = "";
    public List<LegacyAuditRow> History { get; set; } = [];
    public List<LegacyAttachmentRow> Attachments { get; set; } = [];
    public List<LegacyDispatchRow> Dispatches { get; set; } = [];
}
public sealed class LegacyCorrectionRow
{
    public string LegacyId { get; set; } = "";
    public string OriginalInvoiceLegacyId { get; set; } = "";
    public string StornoInvoiceLegacyId { get; set; } = "";
    public string? NewInvoiceLegacyId { get; set; }
}

public sealed class LegacyAuditRow
{
    public string LegacyId { get; set; } = "";
    public DateTimeOffset At { get; set; }
    public string Actor { get; set; } = "";
    public string Action { get; set; } = "";
    public string Description { get; set; } = "";
    public string Snapshot { get; set; } = "";
}

public sealed class LegacyAttachmentRow
{
    public string LegacyId { get; set; } = "";
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public string Base64Content { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public DateTimeOffset UploadedAt { get; set; }
    public string UploadedBy { get; set; } = "";
}

public sealed class LegacyDispatchRow
{
    public string LegacyId { get; set; } = "";
    public string Recipient { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public DispatchKind Kind { get; set; }
    public int Attempts { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset SentAt { get; set; }
    public string ProviderMessageId { get; set; } = "";
}

public sealed class LegacyRuleRow
{
    public string LegacyId { get; set; } = "";
    public long Number { get; set; }
    public long Version { get; set; } = 1;
    public string Name { get; set; } = "";
    public string Company { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public string? TemplateInvoiceLegacyId { get; set; }
    public RuleInput Input { get; set; } = new();
    public bool Archived { get; set; }
    public List<LegacyRuleAuditRow> History { get; set; } = [];
    public List<LegacyRuleStatusRow> Statuses { get; set; } = [];
    public List<LegacyRuleJobRow> Jobs { get; set; } = [];
}
public sealed class LegacyRuleJobRow
{
    public string LegacyId { get; set; } = "";
    public int LegacyJobId { get; set; }
    public string JobNumber { get; set; } = "";
    public bool Obsolete { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ModifiedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public string ModifiedBy { get; set; } = "";
    public List<LegacyRuleJobHistoryRow> History { get; set; } = [];
}
public sealed class LegacyRuleJobHistoryRow
{
    public string LegacyId { get; set; } = "";
    public string JobNumber { get; set; } = "";
    public bool Obsolete { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public DateTimeOffset At { get; set; }
    public string Actor { get; set; } = "";
}

public sealed class LegacyRuleAuditRow
{
    public string LegacyId { get; set; } = "";
    public DateTimeOffset At { get; set; }
    public string Actor { get; set; } = "";
    public string Action { get; set; } = "";
    public string Snapshot { get; set; } = "";
}

public sealed class LegacyRuleStatusRow
{
    public string LegacyId { get; set; } = "";
    public bool Active { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public long Sequence { get; set; }
    public string Reason { get; set; } = "";
}

public sealed class LegacyMasterDataRow
{
    public string LegacyId { get; set; } = "";
    public long Version { get; set; } = 1;
    public MasterDataInput Input { get; set; } = new();
    public DateTimeOffset? SourceModifiedAt { get; set; }
}

public sealed class LegacyExchangeRateRow
{
    public string LegacyId { get; set; } = "";
    public string Company { get; set; } = "";
    public string Currency { get; set; } = "";
    public DateOnly Date { get; set; }
    public decimal HufPerUnit { get; set; }
}

public sealed class LegacyJobAccessRow
{
    public string LegacyId { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Company { get; set; } = "";
    public string JobNumber { get; set; } = "";
    public bool CanEdit { get; set; }
}

public sealed class LegacyExportBatchRow
{
    public string LegacyId { get; set; } = "";
    public string FileName { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string Actor { get; set; } = "";
    public int InvoiceCount { get; set; }
    public string Base64Content { get; set; } = "";
    public string Sha256 { get; set; } = "";
}
