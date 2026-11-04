using BillingRequest.Contracts;

namespace BillingRequest.Domain;

public sealed class Invoice
{
    public int Id { get; set; }
    public long Version { get; set; }
    public string Name { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string Company { get; set; } = "";
    public DateOnly InvoiceDate { get; set; }
    public DateOnly PerformanceDate { get; set; }
    public string Currency { get; set; } = "";
    public RequestStatus Status { get; set; }
    public bool Archived { get; set; }
    public bool SendByPost { get; set; }
    public bool Posted { get; set; }
    public int? RuleId { get; set; }
    public string GenerationKey { get; set; } = "";
    public InvoiceInput Data { get; set; } = new();
    public InvoiceCalculation Totals { get; set; } = null!;
    public string CalculationVersion { get; set; } = "2";
    public string CreatedBy { get; set; } = "";
    public string ExternalId { get; set; } = "";
    public string DocumentNumber { get; set; } = "";
    public InvoiceFormType FormType { get; set; }
    public string OriginalInvoiceNumber { get; set; } = "";
    public bool? InvoiceReceivedByCustomer { get; set; }
    public string ReasonOfModification { get; set; } = "";
    public Guid? ExportBatchId { get; set; }
    public List<AuditEntry> History { get; set; } = [];
    public List<InvoiceAttachment> Attachments { get; set; } = [];
}
public sealed class InvoiceCorrection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int OriginalInvoiceId { get; set; }
    public int StornoInvoiceId { get; set; }
    public int? NewInvoiceId { get; set; }
    public Invoice OriginalInvoice { get; set; } = null!;
    public Invoice StornoInvoice { get; set; } = null!;
    public Invoice? NewInvoice { get; set; }
}
public sealed class AuditEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int InvoiceId { get; set; }
    public DateTimeOffset At { get; set; }
    public string Actor { get; set; } = "";
    public string Action { get; set; } = "";
    public string Description { get; set; } = "";
    public string Snapshot { get; set; } = "";
}

public sealed class BillingRule
{
    public int Id { get; set; }
    public long Version { get; set; }
    public string Name { get; set; } = "";
    public string Company { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public int? TemplateInvoiceId { get; set; }
    public RuleInput Data { get; set; } = new();
    public bool Archived { get; set; }
    public List<RuleJob> Jobs { get; set; } = [];
    public List<RuleAuditEntry> AuditHistory { get; set; } = [];
    public List<RuleStatusEntry> StatusHistory { get; set; } = [];
}
public sealed class RuleJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int RuleId { get; set; }
    public string JobNumber { get; set; } = "";
    public int? LegacyJobId { get; set; }
    public bool Obsolete { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public string CreatedBy { get; set; } = "";
    public string ModifiedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ModifiedAt { get; set; }
    public List<RuleJobHistory> History { get; set; } = [];
}
public sealed class RuleJobHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RuleJobId { get; set; }
    public int RuleId { get; set; }
    public string JobNumber { get; set; } = "";
    public bool Obsolete { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public string Actor { get; set; } = "";
    public DateTimeOffset At { get; set; }
}
