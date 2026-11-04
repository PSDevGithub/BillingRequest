using BillingRequest.Application;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
namespace BillingRequest.Infrastructure;

public sealed class EfBillingStore(BillingDbContext db, ICurrentUser user) : IBillingStore
{
    private IQueryable<Invoice> Visible()
    {
        var query = db.Invoices.AsQueryable();
        if (UserRolePolicy.IsAdministrator(user.Role) || user.Role is UserRole.Finance or UserRole.Dispatch) return query;
        return query.Where(x => x.CreatedBy == user.Id || (x.Data.Lines.All(line => db.JobAccess.Any(a => a.Subject == user.Id && a.Company == x.Company && a.JobNumber == line.JobNumber)) && x.Data.FixedAdminCosts.All(cost => db.JobAccess.Any(a => a.Subject == user.Id && a.Company == x.Company && a.JobNumber == cost.JobNumber))));
    }
    private IQueryable<BillingRule> VisibleRules()
    {
        var query = db.Rules.AsQueryable();
        if (UserRolePolicy.IsAdministrator(user.Role) || user.Role is UserRole.Finance or UserRole.Dispatch) return query;
        return query.Where(rule => rule.CreatedBy == user.Id ||
            (rule.Jobs.Any() && rule.Jobs.Where(job => !job.Obsolete).All(job => db.JobAccess.Any(a => a.Subject == user.Id && a.Company == rule.Company && a.JobNumber == job.JobNumber))) ||
            (!rule.Jobs.Any() && rule.Data.Invoice != null &&
             rule.Data.Invoice.Lines.All(line => db.JobAccess.Any(a => a.Subject == user.Id && a.Company == rule.Company && a.JobNumber == line.JobNumber)) &&
             rule.Data.Invoice.FixedAdminCosts.All(cost => db.JobAccess.Any(a => a.Subject == user.Id && a.Company == rule.Company && a.JobNumber == cost.JobNumber))) ||
            (rule.TemplateInvoiceId != null && Visible().Any(invoice => invoice.Id == rule.TemplateInvoiceId)));
    }
    public async Task EnsureWriteAccess(InvoiceInput input, CancellationToken ct)
    {
        if (UserRolePolicy.IsAdministrator(user.Role)) return;
        var jobs = input.Lines.Select(x => x.JobNumber).Concat(input.FixedAdminCosts.Select(x => x.JobNumber)).Distinct().ToArray();
        var allowed = await db.JobAccess.Where(x => x.Subject == user.Id && x.Company == input.Company && x.CanEdit).Select(x => x.JobNumber).ToArrayAsync(ct);
        InvoicePolicy.Require(jobs.All(allowed.Contains), "Az igény valamely jobjához nincs írási jogosultság.", 403);
    }
    public async Task EnsureRuleWriteAccess(string company, IReadOnlyCollection<string> jobNumbers, CancellationToken ct)
    {
        if (UserRolePolicy.IsAdministrator(user.Role)) return;
        var allowed = await db.JobAccess.Where(x => x.Subject == user.Id && x.Company == company && x.CanEdit).Select(x => x.JobNumber).ToArrayAsync(ct);
        InvoicePolicy.Require(jobNumbers.All(allowed.Contains), "A szabály valamely jobjához nincs írási jogosultság.", 403);
    }
    public async Task<Invoice?> FindInvoice(int id, CancellationToken ct)
    {
        var invoice = await Visible().Include(x => x.History).FirstOrDefaultAsync(x => x.Id == id, ct);
        return invoice;
    }
    public Task<Invoice?> FindInvoiceByExternalId(string company, string externalId, CancellationToken ct)
        => Visible().Include(x => x.History).SingleOrDefaultAsync(x => !x.Archived && x.Company == company && x.ExternalId == externalId, ct);
    public async Task<IReadOnlyList<ExternalLedgerCandidate>> ExternalLedgerCandidates(CancellationToken ct)
        => await Visible().AsNoTracking().Where(x => !x.Archived && x.Status == RequestStatus.Exported && x.ExternalId != "")
            .Select(x => new ExternalLedgerCandidate(x.Company, x.ExternalId)).Distinct().ToListAsync(ct);
    private IQueryable<Invoice> Filtered(InvoiceListQuery request)
    {
        var query = Visible().AsNoTracking().Where(x => !x.Archived);
        if (!string.IsNullOrWhiteSpace(request.Search)) query = query.Where(x => x.Name.Contains(request.Search) || x.CustomerName.Contains(request.Search));
        if (request.Status.HasValue) query = query.Where(x => x.Status == request.Status);
        if (!string.IsNullOrWhiteSpace(request.Number)) query = long.TryParse(request.Number, out var number) ? query.Where(x => x.Id == number) : query.Where(x => false);
        if (!string.IsNullOrWhiteSpace(request.DocumentNumber)) query = query.Where(x => x.DocumentNumber.Contains(request.DocumentNumber));
        if (!string.IsNullOrWhiteSpace(request.Name)) query = query.Where(x => x.Name.Contains(request.Name));
        if (!string.IsNullOrWhiteSpace(request.Customer)) query = query.Where(x => x.CustomerName.Contains(request.Customer));
        if (!string.IsNullOrWhiteSpace(request.Period)) query = FilterPeriod(query, request.Period);
        if (!string.IsNullOrWhiteSpace(request.Deadline)) query = DateOnly.TryParse(request.Deadline, out var deadline) ? query.Where(x => x.Data.InvoiceDeadline == deadline) : query.Where(x => false);
        if (!string.IsNullOrWhiteSpace(request.StatusText))
        {
            var statusText = request.StatusText.Replace(" ", "", StringComparison.Ordinal);
            var statuses = Enum.GetValues<RequestStatus>().Where(x => x.ToString().Contains(statusText, StringComparison.OrdinalIgnoreCase)).ToArray();
            query = query.Where(x => statuses.Contains(x.Status));
        }
        if (!string.IsNullOrWhiteSpace(request.InvoiceType)) query = query.Where(x => x.Data.InvoiceType.Contains(request.InvoiceType));
        return query;
    }
    public async Task<IReadOnlyList<ResponsibleJobKey>> ResponsibleJobs(InvoiceListQuery request, CancellationToken ct)
    {
        var query = Filtered(request);
        var lines = await query.SelectMany(x => x.Data.Lines, (invoice, line) => new { invoice.Company, line.JobNumber })
            .Where(x => x.JobNumber != "").Distinct().ToListAsync(ct);
        var fixedCosts = await query.SelectMany(x => x.Data.FixedAdminCosts, (invoice, cost) => new { invoice.Company, cost.JobNumber })
            .Where(x => x.JobNumber != "").Distinct().ToListAsync(ct);
        return lines.Concat(fixedCosts).Select(x => new ResponsibleJobKey(x.Company, x.JobNumber)).Distinct().ToArray();
    }
    public async Task<PagedResult<Invoice>> ListInvoices(InvoiceListQuery request, CancellationToken ct)
    {
        var query = Filtered(request);
        if (request.ResponsibleFilter)
        {
            var keys = request.ResponsibleJobs ?? [];
            var ps = keys.Where(x => x.Company == "HU_PS").Select(x => x.JobNumber).Distinct().ToArray();
            var aaps = keys.Where(x => x.Company == "HU_AAPS").Select(x => x.JobNumber).Distinct().ToArray();
            var tsps = keys.Where(x => x.Company == "HU_TSPS").Select(x => x.JobNumber).Distinct().ToArray();
            query = query.Where(x =>
                x.Company == "HU_PS" && (x.Data.Lines.Any(line => ps.Contains(line.JobNumber)) || x.Data.FixedAdminCosts.Any(cost => ps.Contains(cost.JobNumber))) ||
                x.Company == "HU_AAPS" && (x.Data.Lines.Any(line => aaps.Contains(line.JobNumber)) || x.Data.FixedAdminCosts.Any(cost => aaps.Contains(cost.JobNumber))) ||
                x.Company == "HU_TSPS" && (x.Data.Lines.Any(line => tsps.Contains(line.JobNumber)) || x.Data.FixedAdminCosts.Any(cost => tsps.Contains(cost.JobNumber))));
        }
        var total = await query.CountAsync(ct);
        IOrderedQueryable<Invoice> ordered = request.SortColumn switch
        {
            1 => request.Descending ? query.OrderByDescending(x => x.DocumentNumber) : query.OrderBy(x => x.DocumentNumber),
            2 => request.Descending ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name),
            3 => request.Descending ? query.OrderByDescending(x => x.CustomerName) : query.OrderBy(x => x.CustomerName),
            4 => request.Descending
                ? query.OrderByDescending(x => x.Data.PeriodicSettlement && x.Data.PeriodStart != null && x.Data.PeriodEnd != null ? x.Data.PeriodStart : x.PerformanceDate).ThenByDescending(x => x.Data.PeriodEnd)
                : query.OrderBy(x => x.Data.PeriodicSettlement && x.Data.PeriodStart != null && x.Data.PeriodEnd != null ? x.Data.PeriodStart : x.PerformanceDate).ThenBy(x => x.Data.PeriodEnd),
            5 => request.Descending ? query.OrderByDescending(x => x.Data.InvoiceDeadline) : query.OrderBy(x => x.Data.InvoiceDeadline),
            6 => request.Descending ? query.OrderByDescending(x => x.Status) : query.OrderBy(x => x.Status),
            7 => request.Descending ? query.OrderByDescending(x => x.Data.InvoiceType) : query.OrderBy(x => x.Data.InvoiceType),
            _ => request.Descending ? query.OrderByDescending(x => x.Id) : query.OrderBy(x => x.Id)
        };
        var items = await ordered.ThenBy(x => x.Id).Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync(ct);
        return new(items, total, request.Page, request.PageSize);
    }
    private static IQueryable<Invoice> FilterPeriod(IQueryable<Invoice> query, string value)
    {
        var text = value.Trim();
        var range = text.Split(" - ", StringSplitOptions.TrimEntries);
        if (range.Length == 2 && TryMonth(range[0], out var rangeStart) && TryMonth(range[1], out var rangeEnd))
            return query.Where(x => x.Data.PeriodicSettlement && x.Data.PeriodStart != null && x.Data.PeriodEnd != null &&
                x.Data.PeriodStart.Value.Year == rangeStart.Year && x.Data.PeriodStart.Value.Month == rangeStart.Month &&
                x.Data.PeriodEnd.Value.Year == rangeEnd.Year && x.Data.PeriodEnd.Value.Month == rangeEnd.Month);
        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", out var date))
            return query.Where(x => (!x.Data.PeriodicSettlement || x.Data.PeriodStart == null || x.Data.PeriodEnd == null) && x.PerformanceDate == date);
        if (TryMonth(text, out var month))
        {
            var next = month.AddMonths(1);
            return query.Where(x =>
                (!x.Data.PeriodicSettlement || x.Data.PeriodStart == null || x.Data.PeriodEnd == null) && x.PerformanceDate >= month && x.PerformanceDate < next ||
                x.Data.PeriodicSettlement && x.Data.PeriodStart != null && x.Data.PeriodEnd != null && (x.Data.PeriodStart >= month && x.Data.PeriodStart < next || x.Data.PeriodEnd >= month && x.Data.PeriodEnd < next));
        }
        if (text.Length == 4 && int.TryParse(text, out var year) && year is >= 1 and <= 9999)
            return query.Where(x => (!x.Data.PeriodicSettlement || x.Data.PeriodStart == null || x.Data.PeriodEnd == null) && x.PerformanceDate.Year == year ||
                x.Data.PeriodicSettlement && x.Data.PeriodStart != null && x.Data.PeriodEnd != null && (x.Data.PeriodStart.Value.Year == year || x.Data.PeriodEnd.Value.Year == year));
        return query.Where(x => false);

        static bool TryMonth(string candidate, out DateOnly month)
            => DateOnly.TryParseExact(candidate, "yyyy-MM", out month) && month.Day == 1;
    }
    public Task<bool> NameExists(string company, string customerCode, string name, int? except, CancellationToken ct)
        => db.Invoices.AnyAsync(x => !x.Archived && x.Company == company && x.CustomerCode == customerCode && x.Name == name && x.Id != except, ct);
    public Task<bool> SimilarInvoiceExists(InvoiceInput input, DateOnly performanceDate, int? except, CancellationToken ct)
        => db.Invoices.AnyAsync(x => !x.Archived && x.Id != except && x.Company == input.Company && x.CustomerCode == input.CustomerCode &&
            x.Data.PeriodicSettlement == input.PeriodicSettlement &&
            (input.PeriodicSettlement
                ? x.Data.PeriodStart == input.PeriodStart && x.Data.PeriodEnd == input.PeriodEnd
                : x.PerformanceDate == performanceDate), ct);
    public async Task<bool> GenerationExists(int ruleId, DateOnly invoiceDate, string key, CancellationToken ct)
        => db.Invoices.Local.Any(x => x.GenerationKey == key || x.RuleId == ruleId && x.InvoiceDate == invoiceDate) ||
           await db.Invoices.AnyAsync(x => x.GenerationKey == key || x.RuleId == ruleId && x.InvoiceDate == invoiceDate, ct);
    public void AddInvoice(Invoice invoice) => db.Invoices.Add(invoice);
    public void AddCorrection(InvoiceCorrection correction) => db.InvoiceCorrections.Add(correction);
    public Task<InvoiceCorrection?> CorrectionForInvoice(int invoiceId, CancellationToken ct)
        => db.InvoiceCorrections.Include(x => x.OriginalInvoice).Include(x => x.StornoInvoice).Include(x => x.NewInvoice)
            .FirstOrDefaultAsync(x => x.OriginalInvoiceId == invoiceId || x.StornoInvoiceId == invoiceId || x.NewInvoiceId == invoiceId, ct);
    public Task<bool> HasGeneratedInvoices(int ruleId, CancellationToken ct) => db.Invoices.AnyAsync(x => x.RuleId == ruleId, ct);
    public async Task<IReadOnlyList<Invoice>> InExportBatch(Guid batchId, CancellationToken ct) => await Visible().Where(x => !x.Archived && x.ExportBatchId == batchId).Include(x => x.History).ToListAsync(ct);
    public async Task<Invoice?> LatestGenerated(int ruleId, DateOnly before, CancellationToken ct)
    {
        var saved = await Visible().Where(x => !x.Archived && x.RuleId == ruleId && x.InvoiceDate < before).OrderByDescending(x => x.InvoiceDate).FirstOrDefaultAsync(ct);
        return db.Invoices.Local.Where(x => !x.Archived && x.RuleId == ruleId && x.InvoiceDate < before).Append(saved).Where(x => x != null).OrderByDescending(x => x!.InvoiceDate).FirstOrDefault();
    }
    public async Task<IReadOnlyList<Invoice>> Report(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");
        var utcFrom = from == DateOnly.MinValue ? DateTimeOffset.MinValue : new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(from.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified), zone), TimeSpan.Zero);
        var utcToExclusive = to == DateOnly.MaxValue ? DateTimeOffset.MaxValue : new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(to.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified), zone), TimeSpan.Zero);
        var query = Visible().AsNoTracking().Include(x => x.History).Where(x => !x.Archived && x.Status == RequestStatus.Completed);
        // SQL Server can apply the ledger timestamp window before materializing the large historical data set.
        // SQLite stores DateTimeOffset as text and cannot translate ordered DateTimeOffset comparisons reliably.
        if (db.Database.IsSqlServer())
            query = query.Where(x => x.Data.PeriodicSettlement
                ? x.Data.PeriodStart >= from && x.Data.PeriodStart <= to
                : x.History.Any(h => h.Action == "LedgerImported" && h.At >= utcFrom && h.At < utcToExclusive));
        var items = await query.ToListAsync(ct);
        return BillingReportPolicy.Select(items, from, to);
    }
    public async Task<IReadOnlyList<BillingRule>> ListRules(CancellationToken ct) => await VisibleRules().Where(x => !x.Archived).OrderBy(x => x.Name).ToListAsync(ct);
    public async Task<IReadOnlyList<Invoice>> FindInvoices(IReadOnlyList<int> ids, CancellationToken ct)
        => await Visible().AsNoTracking().Where(x => ids.Contains(x.Id)).ToListAsync(ct);
    public async Task<IReadOnlySet<int>> RulesWithGeneratedInvoices(IReadOnlyList<int> ruleIds, CancellationToken ct)
        => (await db.Invoices.AsNoTracking().Where(x => x.RuleId != null && ruleIds.Contains(x.RuleId.Value)).Select(x => x.RuleId!.Value).Distinct().ToListAsync(ct)).ToHashSet();
    public Task<BillingRule?> FindRule(int id, CancellationToken ct) => VisibleRules().FirstOrDefaultAsync(x => x.Id == id && !x.Archived, ct);
    public Task<bool> RuleNameExists(string company, string name, int? except, CancellationToken ct)
        => db.Rules.AnyAsync(x => !x.Archived && x.Company == company && x.Name == name && x.Id != except, ct);
    public async Task<IReadOnlyList<Invoice>> GeneratedByRule(int ruleId, CancellationToken ct)
        => await Visible().Where(x => !x.Archived && x.RuleId == ruleId).OrderByDescending(x => x.InvoiceDate).ToListAsync(ct);
    public async Task<IReadOnlyDictionary<string, string>> UserDisplayNames(IEnumerable<string> subjects, CancellationToken ct)
    {
        var keys = subjects.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal).ToArray();
        return await db.UserProfiles.AsNoTracking().Where(x => keys.Contains(x.Subject) && x.DisplayName != "")
            .ToDictionaryAsync(x => x.Subject, x => x.DisplayName, StringComparer.Ordinal, ct);
    }
    public void AddRule(BillingRule rule) => db.Rules.Add(rule);
    public async Task Save(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new BusinessException("Az adatot más módosította. Töltsd újra.", 409); }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteErrorCode: 19 } or Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        { throw new BusinessException("Ütköző név, generálás vagy hivatkozás. Töltsd újra az adatokat.", 409); }
    }
}
