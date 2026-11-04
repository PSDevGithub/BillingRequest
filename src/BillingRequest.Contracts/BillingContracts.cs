using System.ComponentModel.DataAnnotations;

namespace BillingRequest.Contracts;

public enum RequestStatus { Created = 1, Approved = 2, Submitted = 3, Exported = 4, Completed = 5, NotInvoiced = 6, Reverted = 7 }
public enum UserRole { Administrator = 0, Assistant = 1, Manager = 2, Senior = 3, Finance = 4, Dispatch = 5, Supervisor = 6, Developer = 7 }
public static class UserRolePolicy
{
    public static bool IsDeveloper(UserRole role) => role == UserRole.Developer;
    public static bool IsAdministrator(UserRole role) => role is UserRole.Developer or UserRole.Administrator;
    public static bool CanCreate(UserRole role) => IsAdministrator(role) || role is UserRole.Assistant or UserRole.Manager or UserRole.Senior;
}
public enum LineKind { Normal, OutOfPocket, Damages, Advance, OtherFee, Admin }
public enum InvoiceFormType { Normal, Storno, New }

public sealed class InvoiceInput
{
    [Required, StringLength(250)] public string Name { get; set; } = "";
    [Required] public string Company { get; set; } = "HU_PS";
    [Required, StringLength(150)] public string CustomerCode { get; set; } = "";
    [Required, StringLength(250)] public string CustomerName { get; set; } = "";
    public DateOnly InvoiceDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [StringLength(50)] public string PaymentTermCode { get; set; } = "30DAY";
    [Range(0, 365)] public int PaymentDays { get; set; } = 30;
    public DateOnly? FixedDueDate { get; set; }
    public bool PeriodicSettlement { get; set; }
    public DateOnly? PeriodStart { get; set; }
    public DateOnly? PeriodEnd { get; set; }
    public DateOnly? PerformanceDate { get; set; }
    public string Currency { get; set; } = "HUF";
    public string AgreementCurrency { get; set; } = "HUF";
    public decimal ExchangeRate { get; set; } = 1;
    [StringLength(10)] public string LanguageCode { get; set; } = "";
    [StringLength(250)] public string HeaderText { get; set; } = "";
    [StringLength(250)] public string ServiceDescription { get; set; } = "";
    [StringLength(50)] public string CustomerDimension { get; set; } = "";
    [StringLength(50)] public string VatNumber { get; set; } = "";
    [StringLength(50)] public string EuVatNumber { get; set; } = "";
    [StringLength(500)] public string RegisteredAddress { get; set; } = "";
    [StringLength(20)] public string RegisteredPostCode { get; set; } = "";
    [StringLength(50)] public string VatPostingGroup { get; set; } = "";
    public DateOnly? InvoiceDeadline { get; set; }
    [StringLength(10)] public string InvoiceType { get; set; } = "";
    [StringLength(250)] public string RecipientName { get; set; } = "";
    [StringLength(150)] public string RecipientPerson { get; set; } = "";
    [StringLength(150)] public string PostalCountry { get; set; } = "";
    [StringLength(100)] public string PostalCode { get; set; } = "";
    [StringLength(150)] public string PostalCity { get; set; } = "";
    public decimal AdminVatPercent { get; set; } = 27;
    [StringLength(15)] public string AdminVatCode { get; set; } = "27";
    [Range(1, 100)] public int AdminMergeGroup { get; set; } = 1;
    public bool BlockedExport { get; set; }
    public bool ForecastAccepted { get; set; }
    public List<FixedAdminCostInput> FixedAdminCosts { get; set; } = [];
    public bool SendByPost { get; set; }
    public bool SendEmailCentrally { get; set; } = true;
    [StringLength(500)] public string RecipientEmail { get; set; } = "";
    [StringLength(500)] public string PostalAddress { get; set; } = "";
    public string Comment { get; set; } = "";
    public List<LineInput> Lines { get; set; } = [];
}

public sealed class LineInput
{
    public LineKind Kind { get; set; }
    [Required, StringLength(20)] public string JobNumber { get; set; } = "";
    [StringLength(50)] public string BudgetCode { get; set; } = "";
    public int ResourceCode { get; set; }
    [Required, StringLength(200)] public string Description { get; set; } = "";
    [Required, StringLength(20)] public string Unit { get; set; } = "ÓRA";
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal VatPercent { get; set; } = 27;
    public decimal AdminPercent { get; set; }
    [StringLength(15)] public string VatCode { get; set; } = "27";
    public string? Currency { get; set; }
    public decimal? ExchangeRate { get; set; }
    public int MergeGroup { get; set; }
}
public sealed class FixedAdminCostInput
{
    [Required, StringLength(20)] public string JobNumber { get; set; } = "";
    [StringLength(50)] public string BudgetCode { get; set; } = "";
    public decimal NetAmount { get; set; }
}

public sealed record LineAmounts(decimal Net, decimal ConvertedNet, decimal AdminNet, decimal Vat, decimal Gross);
public sealed record InvoiceCalculation(DateOnly DueDate, DateOnly PerformanceDate, decimal Net, decimal AdminNet, decimal Vat, decimal Gross, IReadOnlyList<LineAmounts> Lines);
public sealed record AuditDto(DateTimeOffset At, string Actor, string Action, string Description);
public sealed record ConnectedInvoiceDto(int Id, long Number, string Name, InvoiceFormType FormType, RequestStatus Status);
public sealed record StornoInfoDto(int OriginalInvoiceId, int StornoInvoiceId, int? NewInvoiceId, string OriginalInvoiceNumber, bool? InvoiceReceivedByCustomer, string ReasonOfModification, IReadOnlyList<ConnectedInvoiceDto> ConnectedForms);
public sealed record InvoiceDto(int Id, long Version, RequestStatus Status, InvoiceInput Input, InvoiceCalculation Totals, bool Archived, bool Posted, int? RuleId, IReadOnlyList<AuditDto> History, long Number = 0, string ExternalId = "", string DocumentNumber = "", string CreatedByName = "", long? ParentRuleNumber = null, string ParentRuleName = "", InvoiceFormType FormType = InvoiceFormType.Normal, StornoInfoDto? Storno = null);
public sealed record InvoiceSummary(int Id, string Name, string CustomerName, string Company, DateOnly InvoiceDate, string Currency, RequestStatus Status, decimal Gross, long Version, bool SendByPost, bool Posted, long Number = 0, string DocumentNumber = "", string Period = "", string CreatedBy = "", string InvoiceType = "", string ExternalId = "", DateOnly? InvoiceDeadline = null, bool HasEmailRecipient = false, IReadOnlyList<ResponsiblePerson>? Responsibles = null, bool MatchesOtherResponsible = true, string RecipientName = "", string RecipientPerson = "", string PostalAddress = "", int AttachmentCount = 0);
public sealed record SaveInvoice(InvoiceInput Input, long Version);
public sealed record CreateInvoiceRequest(InvoiceInput Input, IReadOnlyList<Guid> AttachmentDraftIds);
public sealed record CopyInvoiceRequest(InvoiceInput? Input = null);
public sealed record CreateStornoRequest(bool CreateNewForm);
public sealed record StornoCreationResult(InvoiceDto Storno, InvoiceDto? NewForm);
public sealed record UpdateStornoRequest(long Version, bool? InvoiceReceivedByCustomer, string ReasonOfModification);
public sealed record SimilarInvoiceResult(bool Similar);
public sealed record InvoiceActionReadiness(bool IsResponsible, IReadOnlyList<string> MissingJobNumbers);
public sealed record TransitionRequest(RequestStatus Target, long Version, string Reason = "", InvoiceInput? Input = null);
public sealed record VersionRequest(long Version);
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
public sealed record ResponsibleJobKey(string Company, string JobNumber);
public sealed record ResponsibleFilterOptions(IReadOnlyList<ResponsiblePerson> People, bool HasOther);
public sealed class InvoiceListQuery
{
    public string? Search { get; set; }
    public RequestStatus? Status { get; set; }
    public string? Number { get; set; }
    public string? DocumentNumber { get; set; }
    public string? Name { get; set; }
    public string? Customer { get; set; }
    public string? Period { get; set; }
    public string? Deadline { get; set; }
    public string? StatusText { get; set; }
    public string? InvoiceType { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int SortColumn { get; set; }
    public bool Descending { get; set; } = true;
    public bool ResponsibleFilter { get; set; }
    public string? Responsible { get; set; }
    public bool ResponsibleOther { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public IReadOnlyList<ResponsibleJobKey>? ResponsibleJobs { get; set; }
}
public sealed class RuleInput
{
    [Required, StringLength(250)] public string Name { get; set; } = "";
    public int? TemplateInvoiceId { get; set; }
    public InvoiceInput? Invoice { get; set; }
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly? EndDate { get; set; }
    [Range(1, 31)] public int InvoiceDay { get; set; } = 1;
    public int FrequencyMonths { get; set; } = 1;
    [Range(0, 60)] public int CreateDaysBefore { get; set; } = 14;
    public bool Active { get; set; } = true;
    public bool UseLegacyCalendar { get; set; }
    public bool FixedInvoice { get; set; }
    public int LegacyFrequencyId { get; set; } = 1;
    public int InvoiceMonth { get; set; } = 1;
    public int DeadlineFlag { get; set; } = 2;
    public List<RuleJobInput> Jobs { get; set; } = [];
}
public sealed class RuleJobInput
{
    [Required, StringLength(20)] public string JobNumber { get; set; } = "";
    public int? LegacyJobId { get; set; }
    public bool Obsolete { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
}
public sealed record GeneratedInvoiceDto(int Id, long Number, string Name, DateOnly InvoiceDate, RequestStatus Status);
public sealed record RuleDto(int Id, long Version, RuleInput Input, long Number = 0, RuleStatusDto? LastStatus = null, bool? EffectiveActive = null, bool HasGeneratedInvoices = false, IReadOnlyList<GeneratedInvoiceDto>? GeneratedInvoices = null, IReadOnlyList<ResponsiblePerson>? Responsibles = null, bool MatchesOtherResponsible = true);
public sealed record SaveRule(RuleInput Input, long Version, RuleStatusDto? State = null);
public sealed record CopyRuleRequest(string Name, long Version);
public sealed record GenerateRequest(DateOnly AsOf);
public sealed record GenerationResult(int Created, IReadOnlyList<int> InvoiceIds)
{
    public IReadOnlyList<string> Errors { get; init; } = [];
}
public sealed record SessionDto(string Name, UserRole Role, bool LocalOnly);
public sealed record LookupDto(IReadOnlyList<string> Companies, IReadOnlyList<string> Currencies);
