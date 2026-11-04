using BillingRequest.Contracts;
using BillingRequest.Domain;

namespace BillingRequest.Application;

public interface ICurrentUser
{
    string Id { get; }
    string DisplayName => Id;
    UserRole Role { get; }
    int? LegacyUserType => null;
    string? LegacyStaffRole => null;
}
public interface IBillingStore
{
    Task<Invoice?> FindInvoice(int id, CancellationToken ct);
    Task<Invoice?> FindInvoiceByExternalId(string company, string externalId, CancellationToken ct);
    Task<IReadOnlyList<ExternalLedgerCandidate>> ExternalLedgerCandidates(CancellationToken ct);
    Task<PagedResult<Invoice>> ListInvoices(InvoiceListQuery query, CancellationToken ct);
    Task<IReadOnlyList<ResponsibleJobKey>> ResponsibleJobs(InvoiceListQuery query, CancellationToken ct);
    Task<bool> NameExists(string company, string customerCode, string name, int? except, CancellationToken ct);
    Task<bool> SimilarInvoiceExists(InvoiceInput input, DateOnly performanceDate, int? except, CancellationToken ct);
    Task<bool> GenerationExists(int ruleId, DateOnly invoiceDate, string key, CancellationToken ct);
    Task<Invoice?> LatestGenerated(int ruleId, DateOnly before, CancellationToken ct);
    Task<bool> HasGeneratedInvoices(int ruleId, CancellationToken ct);
    Task<IReadOnlyList<Invoice>> InExportBatch(Guid batchId, CancellationToken ct);
    Task<IReadOnlyList<Invoice>> Report(DateOnly from, DateOnly to, CancellationToken ct);
    void AddInvoice(Invoice invoice);
    Task<IReadOnlyList<BillingRule>> ListRules(CancellationToken ct);
    Task<IReadOnlyList<Invoice>> FindInvoices(IReadOnlyList<int> ids, CancellationToken ct);
    Task<IReadOnlySet<int>> RulesWithGeneratedInvoices(IReadOnlyList<int> ruleIds, CancellationToken ct);
    Task<BillingRule?> FindRule(int id, CancellationToken ct);
    Task<bool> RuleNameExists(string company, string name, int? except, CancellationToken ct);
    Task<IReadOnlyList<Invoice>> GeneratedByRule(int ruleId, CancellationToken ct);
    Task<IReadOnlyDictionary<string, string>> UserDisplayNames(IEnumerable<string> subjects, CancellationToken ct);
    Task<InvoiceCorrection?> CorrectionForInvoice(int invoiceId, CancellationToken ct);
    void AddCorrection(InvoiceCorrection correction);
    void AddRule(BillingRule rule);
    Task Save(CancellationToken ct);
    Task EnsureWriteAccess(InvoiceInput input, CancellationToken ct);
    Task EnsureRuleWriteAccess(string company, IReadOnlyCollection<string> jobNumbers, CancellationToken ct);
}
