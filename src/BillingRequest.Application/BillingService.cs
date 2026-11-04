using System.Text.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using static BillingRequest.Domain.InvoicePolicy;

namespace BillingRequest.Application;

public sealed class BillingService(IBillingStore store, ICurrentUser user, TimeProvider clock, IOperationsStore operations)
{
    public Task<PagedResult<InvoiceSummary>> List(string? search, RequestStatus? status, int page, int pageSize, CancellationToken ct)
        => List(new InvoiceListQuery { Search = search, Status = status, Page = page, PageSize = pageSize }, ct);
    public async Task<PagedResult<InvoiceSummary>> List(InvoiceListQuery query, CancellationToken ct)
    {
        Require(query.Page > 0 && query.Page <= 100000 && query.PageSize is > 0 and <= 5000 && query.SortColumn is >= 0 and <= 7, "Érvénytelen lapozás.");
        if (query.ResponsibleFilter) query.ResponsibleJobs = await ResolveResponsibleJobs(query, ct);
        var result = await store.ListInvoices(query, ct);
        return new(await Summaries(result.Items, ct), result.Total, query.Page, query.PageSize);
    }
    public async Task<ResponsibleFilterOptions> ResponsibleOptions(InvoiceListQuery query, CancellationToken ct)
    {
        var context = await ResponsibleContext(query, ct);
        var people = context.SelectMany(x => ResponsibilityPolicy.People(x.Job, user.Role, user.LegacyUserType, user.LegacyStaffRole))
            .DistinctBy(x => x.Id).OrderBy(x => x.Name).ToArray();
        var other = context.Any(x => ResponsibilityPolicy.MatchesOther(x.Job, user.Role, user.LegacyUserType));
        return new(people, other);
    }
    private async Task<IReadOnlyList<ResponsibleJobKey>> ResolveResponsibleJobs(InvoiceListQuery query, CancellationToken ct)
    {
        var selected = (query.Responsible ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);
        var context = await ResponsibleContext(query, ct);
        return context.Where(x =>
                ResponsibilityPolicy.People(x.Job, user.Role, user.LegacyUserType, user.LegacyStaffRole).Any(person => selected.Contains(person.Id)) ||
                query.ResponsibleOther && ResponsibilityPolicy.MatchesOther(x.Job, user.Role, user.LegacyUserType))
            .Select(x => x.Key).Distinct().ToArray();
    }
    private async Task<IReadOnlyList<(ResponsibleJobKey Key, MasterDataInput? Job)>> ResponsibleContext(InvoiceListQuery query, CancellationToken ct)
    {
        var references = await store.ResponsibleJobs(query, ct);
        var jobs = new Dictionary<(string Company, string Code), MasterDataInput>();
        foreach (var company in references.GroupBy(x => x.Company))
            foreach (var job in await operations.Jobs(company.Key, company.Select(x => x.JobNumber).Distinct().ToArray(), ct))
                jobs[(company.Key, job.Data.Code)] = job.Data;
        return references.Select(x => (x, jobs.GetValueOrDefault((x.Company, x.JobNumber)))).ToArray();
    }
    public async Task<InvoiceDto> Get(int id, CancellationToken ct) => await Map(await Find(id, ct), ct);
    public async Task<InvoiceDto> GetByNumber(int number, CancellationToken ct)
        => await Map(await store.FindInvoice(number, ct) is { Archived: false } invoice ? invoice : throw new BusinessException("Az igény nem található.", 404), ct);
    public async Task<InvoiceDto> GetRuleTemplate(int id, CancellationToken ct) => await Map(await RuleTemplate(id, ct), ct);
    public async Task<InvoiceDto> GetRuleTemplateByNumber(int number, CancellationToken ct)
        => await Map(await store.FindInvoice(number, ct) ?? throw new BusinessException("A szabály sablonszámlája nem található.", 409), ct);
    public InvoiceCalculation Preview(InvoiceInput input) => Calculate(input);
    public async Task<InvoiceActionReadiness> ActionReadiness(InvoiceInput input, CancellationToken ct)
    {
        var codes = input.Lines.Select(x => x.JobNumber).Concat(input.FixedAdminCosts.Select(x => x.JobNumber))
            .Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var jobs = await operations.Jobs(input.Company, codes, ct);
        var found = jobs.Select(x => x.Data.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = codes.Where(x => !found.Contains(x)).ToArray();
        return new(jobs.Any(x => ResponsibilityPolicy.IsResponsible(x.Data, user.Id)), missing);
    }
    public async Task<IReadOnlyList<InvoiceSummary>> Report(DateOnly from, DateOnly to, CancellationToken ct)
    {
        Require(to >= from, "A záró dátum nem lehet korábbi a kezdő dátumnál.");
        return await Summaries(await store.Report(from, to, ct), ct);
    }
    private async Task<IReadOnlyList<InvoiceSummary>> Summaries(IReadOnlyList<Invoice> invoices, CancellationToken ct)
    {
        var jobs = new Dictionary<(string Company, string Code), MasterDataInput>();
        var attachmentCounts = await operations.AttachmentCounts(invoices.Select(x => x.Id).ToArray(), ct);
        foreach (var company in invoices.GroupBy(x => x.Company))
        {
            var codes = company.SelectMany(x => x.Data.Lines.Select(l => l.JobNumber).Concat(x.Data.FixedAdminCosts.Select(c => c.JobNumber))).Distinct().ToArray();
            foreach (var job in await operations.Jobs(company.Key, codes, ct)) jobs[(company.Key, job.Data.Code)] = job.Data;
        }
        return invoices.Select(invoice => Summary(invoice) with
        {
            Responsibles = invoice.Data.Lines.Select(x => x.JobNumber).Concat(invoice.Data.FixedAdminCosts.Select(x => x.JobNumber))
                .Distinct().SelectMany(code => ResponsibilityPolicy.People(jobs.GetValueOrDefault((invoice.Company, code)), user.Role, user.LegacyUserType, user.LegacyStaffRole))
                .DistinctBy(x => x.Id).OrderBy(x => x.Name).ToArray(),
            MatchesOtherResponsible = invoice.Data.Lines.Select(x=>x.JobNumber).Concat(invoice.Data.FixedAdminCosts.Select(x=>x.JobNumber))
                .Any(code=>ResponsibilityPolicy.MatchesOther(jobs.GetValueOrDefault((invoice.Company,code)),user.Role,user.LegacyUserType)),
            AttachmentCount = attachmentCounts.GetValueOrDefault(invoice.Id)
        }).ToArray();
    }
    private static InvoiceSummary Summary(Invoice x) => new(x.Id, x.Name, x.CustomerName, x.Company, x.InvoiceDate, x.Currency, x.Status, x.Totals.Gross, x.Version, x.SendByPost, x.Posted, x.Id, x.DocumentNumber ?? "", InvoicePeriodPolicy.Display(x.Data, x.PerformanceDate), x.CreatedBy, x.Data.InvoiceType, x.ExternalId, x.Data.InvoiceDeadline, x.Data.SendEmailCentrally && !string.IsNullOrWhiteSpace(x.Data.RecipientEmail), RecipientName: x.Data.RecipientName, RecipientPerson: x.Data.RecipientPerson, PostalAddress: x.Data.PostalAddress, AttachmentCount: 0);
    public Task<InvoiceDto> Create(InvoiceInput input, CancellationToken ct) => Create(new CreateInvoiceRequest(input, []), ct);
    public async Task<InvoiceDto> Create(CreateInvoiceRequest request, CancellationToken ct)
    {
        WorkflowPolicy.CanCreate(user.Role);
        var input = request.Input;
        Calculate(input);
        await store.EnsureWriteAccess(input, ct);
        Require(request.AttachmentDraftIds is { Count: <= 20 } && request.AttachmentDraftIds.Distinct().Count() == request.AttachmentDraftIds.Count,
            "Legfeljebb 20 különböző csatolmány adható meg.");
        var now = clock.GetUtcNow();
        var drafts = request.AttachmentDraftIds.Count == 0
            ? []
            : await operations.ClaimAttachmentDrafts(request.AttachmentDraftIds, user.Id, now, ct);
        Require(drafts.Count == request.AttachmentDraftIds.Count, "A mentés előtti csatolmány lejárt vagy nem ehhez a felhasználóhoz tartozik.", 409);
        var entity = await NewInvoice(input, null, ct);
        foreach (var draft in drafts)
        {
            entity.Attachments.Add(new InvoiceAttachment
            {
                InvoiceId = entity.Id, FileName = draft.FileName, ContentType = draft.ContentType, Content = draft.Content,
                Length = draft.Length, Sha256 = draft.Sha256, UploadedAt = now, UploadedBy = user.Id
            });
            operations.RemoveAttachmentDraft(draft);
        }
        await store.Save(ct);
        return await Map(entity, ct);
    }
    public async Task<SimilarInvoiceResult> Similar(InvoiceInput input, int? except, CancellationToken ct)
    {
        var calculation = Calculate(input);
        return new(await store.SimilarInvoiceExists(input, calculation.PerformanceDate, except, ct));
    }
    public async Task<InvoiceDto> Update(int id, SaveInvoice request, CancellationToken ct)
    {
        var entity = await Find(id, ct);
        CheckVersion(entity.Version, request.Version);
        WorkflowPolicy.CanEdit(user.Role, entity.Status);
        await CheckName(request.Input, id, ct);
        await store.EnsureWriteAccess(request.Input, ct);
        Apply(entity, request.Input);
        Record(entity, "Modified", "Igény módosítva.");
        await store.Save(ct);
        return await Map(entity, ct);
    }
    public async Task<InvoiceDto> Transition(int id, TransitionRequest request, CancellationToken ct)
    {
        var entity = await Find(id, ct);
        CheckVersion(entity.Version, request.Version);
        WorkflowPolicy.CanTransition(user.Role, entity.Status, request.Target, request.Reason);
        await store.EnsureWriteAccess(entity.Data, ct);
        var statusOnly = request.Target == RequestStatus.NotInvoiced || entity.Status == RequestStatus.NotInvoiced;
        if (statusOnly && request.Input != null)
        {
            Require(JsonSerializer.Serialize(request.Input) == JsonSerializer.Serialize(entity.Data), "A Not invoiced státuszváltás előtt mentse vagy töltse újra a módosított mezőket.", 409);
        }
        else if (request.Input != null)
        {
            WorkflowPolicy.CanEdit(user.Role, entity.Status);
            await CheckName(request.Input, id, ct);
            await store.EnsureWriteAccess(request.Input, ct);
            Apply(entity, request.Input);
            Record(entity, "Modified", "Igény módosítva a státuszváltással együtt.");
        }
        if (request.Target is RequestStatus.Approved or RequestStatus.Submitted)
            Require(entity.Data.ForecastAccepted || string.Equals(entity.Data.InvoiceType, "NCH", StringComparison.OrdinalIgnoreCase), "Before approval or submission, please check and accept the Senior Planning forecast.", 409);
        // Without edited input, approval preserves the saved calculation.
        var old = entity.Status;
        entity.Status = request.Target;
        Record(entity, "StatusChanged", $"{old} → {entity.Status}. {request.Reason}");
        if (entity.FormType == InvoiceFormType.New && request.Target == RequestStatus.Submitted && await store.CorrectionForInvoice(entity.Id, ct) is { } correction)
        {
            var storno = correction.StornoInvoice;
            if (!storno.Archived && storno.Status < RequestStatus.Submitted)
            {
                storno.Status = RequestStatus.Submitted;
                Record(storno, "StatusChanged", "A kapcsolt New form beküldésével automatikusan beküldve.");
            }
        }
        if (request.Target == RequestStatus.Reverted && ValidRecipients(entity.Data.RecipientEmail))
        {
            var key = $"revert:{entity.Id}:{entity.Version}";
            if (!(await operations.Dispatches(ct)).Any(x => x.IdempotencyKey == key))
                operations.Add(new DispatchMessage
                {
                    InvoiceId = entity.Id,
                    Kind = DispatchKind.RevertNotification,
                    IdempotencyKey = key,
                    Recipient = entity.Data.RecipientEmail,
                    Subject = "Prompt E-mail about Rejected BR Form",
                    Body = $"Dear Colleagues,\n\nThe Billing Request form '{entity.Name}' ({entity.Id}) was reverted.\nReason: {request.Reason}\n\nBest Regards,\nPS Invoicing Team",
                    CreatedAt = clock.GetUtcNow(),
                    Version = 1
                });
        }
        await store.Save(ct);
        return await Map(entity, ct);
    }
    public async Task Archive(int id, long version, CancellationToken ct)
    {
        var entity = await Find(id, ct);
        await store.EnsureWriteAccess(entity.Data, ct);
        CheckVersion(entity.Version, version);
        WorkflowPolicy.CanEdit(user.Role, entity.Status);
        Require(entity.Status == RequestStatus.Created && entity.RuleId == null, "Csak kézzel létrehozott új igény archiválható.", 409);
        Require(!(await store.ListRules(ct)).Any(r => r.TemplateInvoiceId == id), "Szabályban használt sablon nem archiválható.", 409);
        if (entity.FormType != InvoiceFormType.Normal && await store.CorrectionForInvoice(entity.Id, ct) is { } correction)
        {
            var connected = new[] { correction.StornoInvoice, correction.NewInvoice }.Where(x => x != null && !x.Archived).Cast<Invoice>().ToArray();
            Require(connected.All(x => x.Status == RequestStatus.Created), "Csak Created állapotú kapcsolt storno/new formok törölhetők.", 409);
            foreach (var invoice in connected) { invoice.Archived = true; Record(invoice, "Archived", "Kapcsolt storno/new igény archiválva."); }
        }
        else { entity.Archived = true; Record(entity, "Archived", "Igény archiválva."); }
        await store.Save(ct);
    }
    public async Task<StornoCreationResult> CreateStorno(int id, CreateStornoRequest request, CancellationToken ct)
    {
        WorkflowPolicy.CanCreate(user.Role);
        var original = await Find(id, ct);
        await store.EnsureWriteAccess(original.Data, ct);
        Require(original.FormType == InvoiceFormType.Normal, "Storno csak normál formból hozható létre.", 409);
        Require(original.Status == RequestStatus.Completed, "Storno csak Completed állapotú formból hozható létre.", 409);
        Require(!string.IsNullOrWhiteSpace(original.DocumentNumber), "A storno létrehozásához az eredeti bizonylatszám szükséges.", 409);
        Require(await store.CorrectionForInvoice(id, ct) == null, "Ehhez a formhoz már tartozik storno.", 409);

        var stornoInput = Clone(original.Data);
        stornoInput.Name = $"STORNO: {original.Name}";
        stornoInput.RecipientEmail = "";
        foreach (var line in stornoInput.Lines) line.UnitPrice = -line.UnitPrice;
        foreach (var cost in stornoInput.FixedAdminCosts) cost.NetAmount = -cost.NetAmount;
        var storno = await NewInvoice(stornoInput, null, ct);
        storno.FormType = InvoiceFormType.Storno;
        storno.OriginalInvoiceNumber = original.DocumentNumber;

        Invoice? replacement = null;
        if (request.CreateNewForm)
        {
            var newInput = Clone(original.Data);
            newInput.Name = $"NEW: {original.Name}";
            newInput.RecipientEmail = "";
            replacement = await NewInvoice(newInput, null, ct);
            replacement.FormType = InvoiceFormType.New;
            replacement.OriginalInvoiceNumber = original.DocumentNumber;
        }
        store.AddCorrection(new InvoiceCorrection { OriginalInvoice = original, StornoInvoice = storno, NewInvoice = replacement });
        Record(original, "StornoCreated", request.CreateNewForm ? "Storno és New form létrehozva." : "Storno form létrehozva.");
        await store.Save(ct);
        return new(await Map(storno, ct), replacement == null ? null : await Map(replacement, ct));
    }
    public async Task<InvoiceDto> UpdateStorno(int id, UpdateStornoRequest request, CancellationToken ct)
    {
        var entity = await Find(id, ct);
        CheckVersion(entity.Version, request.Version);
        WorkflowPolicy.CanEdit(user.Role, entity.Status);
        Require(entity.FormType is InvoiceFormType.Storno or InvoiceFormType.New, "Ez nem storno/new form.", 409);
        Require(request.ReasonOfModification?.Length <= 1000, "A módosítás oka legfeljebb 1000 karakter lehet.");
        var correction = await store.CorrectionForInvoice(id, ct) ?? throw new BusinessException("A storno kapcsolat nem található.", 409);
        foreach (var target in new[] { correction.StornoInvoice, correction.NewInvoice }.Where(x => x != null).Cast<Invoice>())
        {
            if (target.Id != entity.Id && target.Status != RequestStatus.Created) continue;
            target.InvoiceReceivedByCustomer = request.InvoiceReceivedByCustomer;
            target.ReasonOfModification = request.ReasonOfModification?.Trim() ?? "";
            if (target.Id == entity.Id) Record(target, "StornoModified", "Storno információ módosítva.");
        }
        await store.Save(ct);
        return await Map(entity, ct);
    }
    public async Task<InvoiceDto> Copy(int id, CopyInvoiceRequest request, CancellationToken ct)
    {
        var original = await Find(id, ct);
        var input = Clone(request.Input ?? original.Data);
        if (request.Input == null) input.Name = input.Name[..Math.Min(205, input.Name.Length)] + " – " + Guid.NewGuid().ToString("N");
        input.InvoiceDeadline = null;
        var customer = await operations.FindMaster(MasterDataKind.Customer, input.Company, input.CustomerCode, ct);
        if (customer != null)
        {
            var paymentTerm = string.IsNullOrWhiteSpace(customer.Data.PaymentTerm) ? null
                : await operations.FindMaster(MasterDataKind.PaymentTerm, input.Company, customer.Data.PaymentTerm, ct);
            CustomerCopyPolicy.Refresh(input, customer.Data, paymentTerm?.Data);
        }
        return await Create(input, ct);
    }
    private async Task<Invoice> NewInvoice(InvoiceInput input, (int Id, string Key)? rule, CancellationToken ct)
    {
        await CheckName(input, null, ct);
        var entity = new Invoice { CreatedBy = user.Id, Status = RequestStatus.Created, RuleId = rule?.Id, GenerationKey = rule?.Key ?? Guid.NewGuid().ToString("N") };
        Apply(entity, input);
        Record(entity, "Created", rule == null ? "Igény létrehozva." : "Szabály alapján generálva.");
        store.AddInvoice(entity);
        return entity;
    }
    private static void Apply(Invoice entity, InvoiceInput input)
    {
        entity.Totals = Calculate(input);
        entity.CalculationVersion = InvoicePolicy.CalculationVersion;
        entity.Data = Clone(input);
        entity.Name = input.Name.Trim();
        entity.CustomerName = input.CustomerName.Trim();
        entity.CustomerCode = input.CustomerCode.Trim();
        entity.Company = input.Company;
        entity.InvoiceDate = input.InvoiceDate;
        entity.PerformanceDate = entity.Totals.PerformanceDate;
        entity.Currency = input.Currency;
        entity.SendByPost = input.SendByPost;
    }
    private async Task CheckName(InvoiceInput input, int? except, CancellationToken ct)
    {
        Calculate(input);
        Require(!await store.NameExists(input.Company, input.CustomerCode.Trim(), input.Name.Trim(), except, ct), "Ezzel a névvel már létezik igény ennél az ügyfélnél.", 409);
    }
    private async Task<Invoice> Find(int id, CancellationToken ct)
        => await store.FindInvoice(id, ct) is { Archived: false } entity ? entity : throw new BusinessException("Az igény nem található.", 404);
    private async Task<Invoice> RuleTemplate(int id, CancellationToken ct)
        => await store.FindInvoice(id, ct) ?? throw new BusinessException("A szabály sablonszámlája nem található.", 409);
    private void Record(Invoice entity, string action, string description)
    {
        entity.Version++;
        entity.History.Add(new AuditEntry { InvoiceId = entity.Id, At = clock.GetUtcNow(), Actor = user.Id, Action = action, Description = description, Snapshot = JsonSerializer.Serialize(new { entity.Status, entity.Data, entity.Totals, entity.Archived }) });
    }
    private static InvoiceInput Clone(InvoiceInput input) => JsonSerializer.Deserialize<InvoiceInput>(JsonSerializer.Serialize(input))!;
    private async Task<InvoiceDto> Map(Invoice entity, CancellationToken ct)
    {
        var actors = entity.History.Select(x => x.Actor).Append(entity.CreatedBy).Distinct(StringComparer.Ordinal).ToArray();
        var names = await store.UserDisplayNames(actors, ct);
        var parent = entity.RuleId is { } ruleId ? await store.FindRule(ruleId, ct) : null;
        StornoInfoDto? storno = null;
        if (await store.CorrectionForInvoice(entity.Id, ct) is { } correction)
        {
            var connected = new[] { correction.OriginalInvoice, correction.StornoInvoice, correction.NewInvoice }.Where(x => x != null && x.Id != entity.Id).Cast<Invoice>()
                .Select(x => new ConnectedInvoiceDto(x.Id, x.Id, x.Name, x.FormType, x.Status)).ToArray();
            storno = new(correction.OriginalInvoiceId, correction.StornoInvoiceId, correction.NewInvoiceId, correction.StornoInvoice.OriginalInvoiceNumber,
                correction.StornoInvoice.InvoiceReceivedByCustomer, correction.StornoInvoice.ReasonOfModification, connected);
        }
        return new(entity.Id, entity.Version, entity.Status, Clone(entity.Data), entity.Totals, entity.Archived, entity.Posted, entity.RuleId,
            entity.History.OrderBy(x => x.At).Select(x => new AuditDto(x.At, names.GetValueOrDefault(x.Actor, x.Actor), x.Action, x.Description)).ToArray(),
            entity.Id, entity.ExternalId, entity.DocumentNumber, names.GetValueOrDefault(entity.CreatedBy, entity.CreatedBy), parent?.Id, parent?.Name ?? "", entity.FormType, storno);
    }
    public static void CheckVersion(long actual, long expected) => Require(actual == expected, "Az adat időközben módosult. Töltsd újra mentés előtt.", 409);

    public async Task<IReadOnlyList<RuleDto>> Rules(CancellationToken ct)
    {
        var rules = await store.ListRules(ct);
        var ids = rules.Select(x => x.Id).ToArray();
        var templateIds = rules.Where(x => x.Data.Invoice == null && x.TemplateInvoiceId != null).Select(x => x.TemplateInvoiceId!.Value).Distinct().ToArray();
        var templates = (await store.FindInvoices(templateIds, ct)).ToDictionary(x => x.Id);
        var states = (await operations.RuleStatuses(ids, ct)).GroupBy(x => x.RuleId).ToDictionary(x => x.Key, x => x.ToArray());
        var generated = await store.RulesWithGeneratedInvoices(ids, ct);
        var inputs = rules.ToDictionary(x => x.Id, rule =>
        {
            var input = CloneRule(rule.Data);
            input.Jobs = RuleJobs(rule);
            if (input.Invoice == null && rule.TemplateInvoiceId is { } templateId && templates.TryGetValue(templateId, out var template)) input.Invoice = Clone(template.Data);
            return input;
        });
        var jobs = new Dictionary<(string Company, string Code), MasterDataInput>();
        foreach (var company in inputs.Values.Where(x => x.Invoice != null).Select(x => x.Invoice!).GroupBy(x => x.Company))
        {
            var codes = company.SelectMany(x => x.Lines.Select(l => l.JobNumber).Concat(x.FixedAdminCosts.Select(c => c.JobNumber))).Distinct().ToArray();
            foreach (var job in await operations.Jobs(company.Key, codes, ct)) jobs[(company.Key, job.Data.Code)] = job.Data;
        }
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), "Europe/Budapest").DateTime);
        return rules.Select(rule =>
        {
            var input = inputs[rule.Id];
            var history = states.GetValueOrDefault(rule.Id, []);
            var last = history.OrderByDescending(x => x.Sequence).FirstOrDefault();
            var effective = history.Where(x => x.EffectiveFrom <= today).OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Sequence).FirstOrDefault()?.Active ?? rule.Data.Active;
            var codes = input.Jobs.Where(x => !x.Obsolete).Select(x => x.JobNumber).Distinct().ToArray();
            var people = input.Invoice == null ? [] : codes.SelectMany(code => ResponsibilityPolicy.People(jobs.GetValueOrDefault((input.Invoice.Company, code)), user.Role, user.LegacyUserType, user.LegacyStaffRole)).DistinctBy(x => x.Id).OrderBy(x => x.Name).ToArray();
            var other = input.Invoice != null && codes.Any(code => ResponsibilityPolicy.MatchesOther(jobs.GetValueOrDefault((input.Invoice.Company, code)), user.Role, user.LegacyUserType));
            return new RuleDto(rule.Id, rule.Version, input, rule.Id, last == null ? null : new(last.Active, last.EffectiveFrom, last.Reason), effective, generated.Contains(rule.Id), [], people, other);
        }).ToArray();
    }
    public async Task<RuleDto> GetRule(int id, CancellationToken ct)
        => await MapRule(await store.FindRule(id, ct) ?? throw new BusinessException("A szabály nem található.", 404), ct);
    public async Task<RuleDto> GetRuleByNumber(int number, CancellationToken ct)
        => await MapRule(await store.FindRule(number, ct) ?? throw new BusinessException("A szabály nem található.", 404), ct);
    private async Task<RuleDto> MapRule(BillingRule rule, CancellationToken ct)
    {
        var input = CloneRule(rule.Data);
        input.Jobs = RuleJobs(rule);
        if (input.Invoice == null && rule.TemplateInvoiceId is { } templateId)
            input.Invoice = Clone((await RuleTemplate(templateId, ct)).Data);
        var states = await operations.RuleStatuses(rule.Id, ct);
        var last = states.OrderByDescending(x => x.Sequence).FirstOrDefault();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), "Europe/Budapest").DateTime);
        var effective = states.Where(x => x.EffectiveFrom <= today).OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Sequence).FirstOrDefault()?.Active ?? rule.Data.Active;
        var generated = (await store.GeneratedByRule(rule.Id, ct)).Select(x => new GeneratedInvoiceDto(x.Id, x.Id, x.Name, x.InvoiceDate, x.Status)).ToArray();
        Require(input.Invoice != null, $"A(z) {rule.Name} szabályhoz nincs számlaadat.", 409);
        var jobs = input.Jobs.Where(x => !x.Obsolete).Select(x => x.JobNumber).Distinct().ToArray();
        var master = await operations.Jobs(input.Invoice.Company, jobs, ct);
        var people = master.SelectMany(x => ResponsibilityPolicy.People(x.Data, user.Role, user.LegacyUserType, user.LegacyStaffRole)).DistinctBy(x => x.Id).OrderBy(x => x.Name).ToArray();
        var other = jobs.Any(code => ResponsibilityPolicy.MatchesOther(master.FirstOrDefault(x => x.Data.Code == code)?.Data, user.Role, user.LegacyUserType));
        return new(rule.Id, rule.Version, input, rule.Id, last == null ? null : new(last.Active, last.EffectiveFrom, last.Reason), effective, generated.Length != 0, generated, people, other);
    }
    public async Task<RuleDto> SaveRule(int? id, SaveRule request, CancellationToken ct)
    {
        WorkflowPolicy.CanCreate(user.Role);
        var entity = id == null ? new BillingRule() : await store.FindRule(id.Value, ct) ?? throw new BusinessException("A szabály nem található.", 404);
        CheckVersion(entity.Version, request.Version);
        InvoiceInput? templateData = null;
        if (request.Input.TemplateInvoiceId is { } templateId)
        {
            var template = id != null && entity.TemplateInvoiceId == templateId ? await RuleTemplate(templateId, ct) : await Find(templateId, ct);
            await store.EnsureWriteAccess(template.Data, ct);
            Require(template.RuleId == null, "Generált igény nem használható sablonként.");
            templateData = template.Data;
        }
        var input = CloneRule(request.Input);
        input.Invoice ??= Clone(entity.Data.Invoice ?? templateData ?? throw new BusinessException("Önálló szabályhoz teljes számlaadat szükséges."));
        input.Invoice.Name = input.Name.Trim();
        NormalizeRuleJobs(input);
        var activeJobNumbers = input.Jobs.Where(x => !x.Obsolete).Select(x => x.JobNumber).ToArray();
        Require(activeJobNumbers.Length != 0, "Legalább egy aktív job szükséges a szabályhoz.");
        await store.EnsureRuleWriteAccess(input.Invoice.Company, activeJobNumbers, ct);
        var jobMaster = await operations.Jobs(input.Invoice.Company, activeJobNumbers, ct);
        if (jobMaster.Any(x => string.Equals(x.Data.JobCategory, "Non Chargeable", StringComparison.OrdinalIgnoreCase))) input.Invoice.InvoiceType = "NCH";
        else if (jobMaster.Count == activeJobNumbers.Length) input.Invoice.InvoiceType = "CH";
        Calculate(input.Invoice);
        await store.EnsureWriteAccess(input.Invoice, ct);
        RecurrencePolicy.Validate(input);
        Require(!await store.RuleNameExists(input.Invoice.Company, input.Name.Trim(), id, ct), "Ezzel a névvel már létezik szabály ennél a cégnél.", 409);
        if (request.State is { } state)
            Require(state.EffectiveFrom >= input.StartDate && state.EffectiveFrom.Year <= 2100 && !string.IsNullOrWhiteSpace(state.Reason) && state.Reason.Length <= 1000, "Érvényes állapotdátum és indoklás szükséges.");
        var baselineActive = entity.Data.Active;
        entity.Name = input.Name.Trim();
        entity.Company = input.Invoice.Company;
        entity.Data = input;
        if (id != null && request.State != null) entity.Data.Active = baselineActive;
        entity.TemplateInvoiceId = input.TemplateInvoiceId;
        if (id == null) entity.CreatedBy = user.Id;
        SynchronizeRuleJobs(entity, input.Jobs);
        entity.Version++;
        if (id == null) store.AddRule(entity);
        entity.AuditHistory.Add(new RuleAuditEntry { RuleId = entity.Id, Actor = user.Id, At = clock.GetUtcNow(), Action = id == null ? "Created" : "Modified", Snapshot = JsonSerializer.Serialize(entity.Data) });
        if (request.State is { } scheduled)
        {
            entity.StatusHistory.Add(new RuleStatusEntry { RuleId = entity.Id, Active = scheduled.Active, EffectiveFrom = scheduled.EffectiveFrom, Sequence = entity.Version, Reason = scheduled.Reason });
            entity.AuditHistory.Add(new RuleAuditEntry { RuleId = entity.Id, Actor = user.Id, At = clock.GetUtcNow(), Action = "StatusScheduled", Snapshot = JsonSerializer.Serialize(scheduled) });
        }
        await store.Save(ct);
        return await MapRule(entity, ct);
    }
    public async Task<RuleDto> CopyRule(int id, CopyRuleRequest request, CancellationToken ct)
    {
        WorkflowPolicy.CanCreate(user.Role);
        var source = await store.FindRule(id, ct) ?? throw new BusinessException("A szabály nem található.", 404);
        CheckVersion(source.Version, request.Version);
        Require(!string.IsNullOrWhiteSpace(request.Name) && request.Name.Length <= 200, "Az új szabálynév kötelező, legfeljebb 200 karakter lehet.");
        var input = CloneRule(source.Data);
        if (input.Invoice == null && source.TemplateInvoiceId is { } templateId) input.Invoice = Clone((await RuleTemplate(templateId, ct)).Data);
        input.Name = request.Name.Trim();
        input.Active = false;
        return await SaveRule(null, new SaveRule(input, 0), ct);
    }
    public async Task<GenerationResult> Generate(DateOnly asOf, CancellationToken ct)
    {
        Require(UserRolePolicy.IsAdministrator(user.Role) || user.Role == UserRole.Finance, "Nincs generálási jogosultság.", 403);
        Require(asOf.Year is >= 2000 and <= 2100, "Érvénytelen generálási dátum.");
        var generated = new List<Invoice>();
        var errors = new List<string>();
        var scheduled = new List<(BillingRule Rule, IReadOnlyList<DateOnly> Dates)>();
        foreach (var rule in await store.ListRules(ct))
        {
            try
            {
                var schedule = CloneRule(rule.Data); schedule.TemplateInvoiceId ??= rule.TemplateInvoiceId;
                var dates = RecurrencePolicy.Occurrences(schedule, asOf.AddDays(-9), asOf.AddDays(schedule.CreateDaysBefore));
                if (dates.Count != 0) scheduled.Add((rule, dates));
            }
            catch (BusinessException exception) { errors.Add($"{rule.Id} - {rule.Name}: {exception.Message}"); }
        }
        var statesByRule = (await operations.RuleStatuses(scheduled.Select(x => x.Rule.Id).ToArray(), ct))
            .GroupBy(x => x.RuleId).ToDictionary(x => x.Key, x => x.ToArray());
        var jobsByKey = new Dictionary<(string Company, string Code), MasterDataEntry>();
        foreach (var company in scheduled.GroupBy(x => x.Rule.Company, StringComparer.OrdinalIgnoreCase))
        {
            var codes = company.SelectMany(x => x.Rule.Jobs).Select(x => x.JobNumber).Where(x => x.Length != 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            foreach (var job in await operations.Jobs(company.Key, codes, ct)) jobsByKey[(company.Key.ToUpperInvariant(), job.Data.Code.ToUpperInvariant())] = job;
        }
        var ratesByCompany = new Dictionary<string, IReadOnlyList<ExchangeRate>>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in scheduled)
        {
            var rule = item.Rule;
            var schedule = CloneRule(rule.Data);
            schedule.TemplateInvoiceId ??= rule.TemplateInvoiceId;
            var dates = item.Dates;
            InvoiceInput? blueprint;
            try
            {
                blueprint = rule.Data.Invoice != null ? Clone(rule.Data.Invoice)
                    : rule.TemplateInvoiceId is { } templateId ? Clone((await RuleTemplate(templateId, ct)).Data) : null;
            }
            catch (BusinessException exception)
            {
                errors.Add($"{rule.Id} - {rule.Name}: {exception.Message}");
                continue;
            }
            if (blueprint == null)
            {
                errors.Add($"{rule.Id} - {rule.Name}: nincs generálási számlaadat.");
                continue;
            }
            var states = statesByRule.GetValueOrDefault(rule.Id, []);
            foreach (var date in dates)
            {
                var active = states.Where(x => x.EffectiveFrom <= date).OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Sequence).FirstOrDefault()?.Active ?? rule.Data.Active;
                if (!active) continue;
                var key = $"{rule.Id}:{date:yyyy-MM-dd}";
                if (await store.GenerationExists(rule.Id, date, key, ct)) continue;
                try
                {
                    var latest = rule.Data.FixedInvoice ? null : await store.LatestGenerated(rule.Id, date, ct);
                    var input = latest == null ? Clone(blueprint) : Clone(latest.Data);
                    var activeJobs = rule.Jobs.Where(x => !x.Obsolete && x.ValidFrom <= date && (x.ValidTo == null || x.ValidTo >= date))
                        .Select(x => x.JobNumber).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    if (activeJobs.Count != 0)
                    {
                        input.Lines = input.Lines.Where(x => activeJobs.Contains(x.JobNumber)).ToList();
                        input.FixedAdminCosts = input.FixedAdminCosts.Where(x => activeJobs.Contains(x.JobNumber)).ToList();
                        if (latest != null)
                        {
                            // A newly activated job does not yet exist on the last generated invoice. In that case
                            // retain the latest values for existing jobs and restore only the missing job from the rule blueprint.
                            var lineJobs = input.Lines.Select(x => x.JobNumber).ToHashSet(StringComparer.OrdinalIgnoreCase);
                            input.Lines.AddRange(Clone(blueprint).Lines.Where(x => activeJobs.Contains(x.JobNumber) && !lineJobs.Contains(x.JobNumber)));
                            var costJobs = input.FixedAdminCosts.Select(x => x.JobNumber).ToHashSet(StringComparer.OrdinalIgnoreCase);
                            input.FixedAdminCosts.AddRange(Clone(blueprint).FixedAdminCosts.Where(x => activeJobs.Contains(x.JobNumber) && !costJobs.Contains(x.JobNumber)));
                        }
                    }
                    Require(input.Lines.Count != 0, $"A(z) {rule.Name} szabály aktív jobjaihoz nincs generálható számlatétel.", 409);
                    var jobMaster = activeJobs.Select(code => jobsByKey.GetValueOrDefault((input.Company.ToUpperInvariant(), code.ToUpperInvariant()))).Where(x => x != null).Cast<MasterDataEntry>().ToArray();
                    input.InvoiceType = jobMaster.Any(x => string.Equals(x.Data.JobCategory, "Non Chargeable", StringComparison.OrdinalIgnoreCase)) ? "NCH" : "CH";
                    input.Name = $"{rule.Name}_{FrequencyName(rule.Data)}_{DeadlineName(rule.Data.DeadlineFlag)}_{date:yyyy-MM-dd}";
                    input.InvoiceDate = date;
                    input.FixedDueDate = null;
                    input.PerformanceDate = null;
                    if (input.PeriodicSettlement)
                    {
                        input.PeriodEnd = new DateOnly(date.Year, date.Month, 1).AddDays(-1);
                        input.PeriodStart = new DateOnly(input.PeriodEnd.Value.Year, input.PeriodEnd.Value.Month, 1).AddMonths(1 - rule.Data.FrequencyMonths);
                    }
                    if (!ratesByCompany.TryGetValue(input.Company, out var rates)) ratesByCompany[input.Company] = rates = await operations.Rates(input.Company, ct);
                    if (input.Currency != input.AgreementCurrency)
                        input.ExchangeRate = CurrencyPolicy.CrossRate(rates, input.AgreementCurrency, input.Currency, date);
                    foreach (var line in input.Lines.Where(x => !string.IsNullOrEmpty(x.Currency) || x.ExchangeRate != null))
                        line.ExchangeRate = CurrencyPolicy.CrossRate(rates, string.IsNullOrEmpty(line.Currency) ? input.AgreementCurrency : line.Currency, input.Currency, date);
                    // Legacy-generated invoices predate GenerationKey. Their unique legacy name is the compatibility key.
                    if (await store.NameExists(input.Company, input.CustomerCode, input.Name, null, ct)) continue;
                    var invoice = await NewInvoice(input, (rule.Id, key), ct);
                    generated.Add(invoice);
                }
                catch (BusinessException exception)
                {
                    errors.Add($"{rule.Id} - {rule.Name} ({date:yyyy-MM-dd}): {exception.Message}");
                }
            }
        }
        // One transaction for the whole batch; unique generation key also protects concurrent workers.
        await store.Save(ct);
        return new(generated.Count, generated.Select(x => x.Id).ToArray()) { Errors = errors };
    }
    private static RuleInput CloneRule(RuleInput input) => JsonSerializer.Deserialize<RuleInput>(JsonSerializer.Serialize(input))!;
    private static List<RuleJobInput> RuleJobs(BillingRule rule)
        => rule.Jobs.OrderBy(x => x.Obsolete).ThenBy(x => x.JobNumber).Select(x => new RuleJobInput
        {
            JobNumber = x.JobNumber, LegacyJobId = x.LegacyJobId, Obsolete = x.Obsolete,
            ValidFrom = x.ValidFrom, ValidTo = x.ValidTo
        }).ToList();
    private static void NormalizeRuleJobs(RuleInput input)
    {
        if (input.Jobs.Count == 0 && input.Invoice != null)
            input.Jobs = input.Invoice.Lines.Select(x => x.JobNumber).Concat(input.Invoice.FixedAdminCosts.Select(x => x.JobNumber))
                .Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(x => new RuleJobInput { JobNumber = x.Trim(), ValidFrom = input.StartDate }).ToList();
        input.Jobs = input.Jobs.Where(x => !string.IsNullOrWhiteSpace(x.JobNumber))
            .GroupBy(x => x.JobNumber.Trim(), StringComparer.OrdinalIgnoreCase).Select(x => x.First()).ToList();
    }
    private void SynchronizeRuleJobs(BillingRule rule, IReadOnlyList<RuleJobInput> requested)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, "Europe/Budapest").DateTime);
        var requestedByCode = requested.ToDictionary(x => x.JobNumber, StringComparer.OrdinalIgnoreCase);
        foreach (var item in requested)
        {
            var job = rule.Jobs.FirstOrDefault(x => string.Equals(x.JobNumber, item.JobNumber, StringComparison.OrdinalIgnoreCase));
            if (job == null)
            {
                job = new RuleJob { RuleId = rule.Id, JobNumber = item.JobNumber, LegacyJobId = item.LegacyJobId, Obsolete = item.Obsolete,
                    ValidFrom = item.ValidFrom ?? today, ValidTo = item.Obsolete ? item.ValidTo ?? today : null,
                    CreatedBy = user.Id, ModifiedBy = user.Id, CreatedAt = now, ModifiedAt = now };
                rule.Jobs.Add(job);
                operations.Add(new RuleJobHistory { RuleJobId = job.Id, RuleId = rule.Id, JobNumber = job.JobNumber, Obsolete = job.Obsolete,
                    ValidFrom = job.ValidFrom, ValidTo = job.ValidTo, Actor = user.Id, At = now });
            }
            else if (job.Obsolete != item.Obsolete)
            {
                job.Obsolete = item.Obsolete; job.ValidTo = item.Obsolete ? item.ValidTo ?? today : null; job.ModifiedBy = user.Id; job.ModifiedAt = now;
                operations.Add(new RuleJobHistory { RuleJobId = job.Id, RuleId = rule.Id, JobNumber = job.JobNumber, Obsolete = job.Obsolete,
                    ValidFrom = job.ValidFrom, ValidTo = job.ValidTo, Actor = user.Id, At = now });
            }
        }
        foreach (var job in rule.Jobs.Where(x => !x.Obsolete && !requestedByCode.ContainsKey(x.JobNumber)))
        {
            job.Obsolete = true; job.ValidTo = today; job.ModifiedBy = user.Id; job.ModifiedAt = now;
            operations.Add(new RuleJobHistory { RuleJobId = job.Id, RuleId = rule.Id, JobNumber = job.JobNumber, Obsolete = true,
                ValidFrom = job.ValidFrom, ValidTo = job.ValidTo, Actor = user.Id, At = now });
        }
    }
    private static string FrequencyName(RuleInput rule) => rule.LegacyFrequencyId switch
    {
        3 => "Quarterly", 4 => "Twice-yearly", 5 => "Yearly", _ => rule.FrequencyMonths switch { 3 => "Quarterly", 6 => "Twice-yearly", 12 => "Yearly", _ => "Monthly" }
    };
    private static string DeadlineName(int value) => value switch { 1 => "Advance", 3 => "Following", _ => "Current" };
}
