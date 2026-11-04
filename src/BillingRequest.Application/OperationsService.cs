using System.Security.Cryptography;
using System.Text.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using static BillingRequest.Domain.InvoicePolicy;
namespace BillingRequest.Application;

public sealed partial class OperationsService(IBillingStore invoices, IOperationsStore store, ICurrentUser user, TimeProvider clock, IInvoiceDocumentSource? documents = null, ISeniorPlanningSource? seniorPlanning = null)
{
    private void Admin() => Require(UserRolePolicy.IsAdministrator(user.Role), "Adminisztrátori jogosultság szükséges.", 403);
    private void Finance() => Require(UserRolePolicy.IsAdministrator(user.Role) || user.Role == UserRole.Finance, "Pénzügyi jogosultság szükséges.", 403);
    private async Task<Invoice> Invoice(int id, CancellationToken ct)
        => await invoices.FindInvoice(id, ct) is { Archived: false } value ? value : throw new BusinessException("Az igény nem található.", 404);
    private void Audit(Invoice invoice, string action, string description)
    {
        invoice.Version++;
        invoice.History.Add(new AuditEntry { InvoiceId = invoice.Id, At = clock.GetUtcNow(), Actor = user.Id, Action = action, Description = description,
            Snapshot = JsonSerializer.Serialize(new { invoice.Status, invoice.Data, invoice.Totals, invoice.Archived, invoice.DocumentNumber, invoice.ExternalId, invoice.ExportBatchId, invoice.CalculationVersion }) });
    }
    public Task<IReadOnlyList<MasterDataDto>> MasterData(MasterDataKind? kind, string? company, string? search, bool includeInactive, CancellationToken ct)
        => MasterData(kind, company, search, includeInactive, 2000, ct);
    public async Task<IReadOnlyList<MasterDataDto>> MasterData(MasterDataKind? kind, string? company, string? search, bool includeInactive, int limit, CancellationToken ct)
    {
        Require(limit is > 0 and <= 2000, "Érvénytelen találati korlát.");
        return (await store.MasterData(kind, company, search, includeInactive, limit, ct)).Select(x => new MasterDataDto(x.Id, x.Version, x.Data)).ToArray();
    }
    public async Task<MasterDataDto> SaveMaster(Guid? id, SaveMasterData command, CancellationToken ct)
    {
        Admin(); Require(command.Input != null, "Hiányzó törzsadat."); ValidateObject(command.Input);
        Require(Enum.IsDefined(command.Input.Kind) && Companies.Contains(command.Input.Company), "Érvénytelen törzsadattípus vagy cég.");
        var entity = id == null ? new MasterDataEntry() : await store.FindMaster(id.Value, ct) ?? throw new BusinessException("Nem található.", 404);
        Require(id == null || entity.SourceSystem == "Manual", "A szinkronizált törzsadat csak a forrásrendszerből módosítható.", 409);
        BillingService.CheckVersion(entity.Version, command.Version);
        entity.Data = command.Input; entity.Version++;
        if (id == null) store.Add(entity);
        await store.Save(ct); return new(entity.Id, entity.Version, entity.Data);
    }
    public async Task SaveRate(ExchangeRateInput input, CancellationToken ct)
    {
        Admin(); Require(Companies.Contains(input.Company) && Currencies.Contains(input.Currency) && input.HufPerUnit is > 0 and < 1000000 && input.Date.Year is >= 2000 and <= 2100, "Érvénytelen árfolyam.");
        Require(input.Currency != "HUF" || input.HufPerUnit == 1, "HUF árfolyama 1.");
        var existing = (await store.Rates(input.Company, ct)).FirstOrDefault(x => x.Currency == input.Currency && x.Date == input.Date);
        if (existing != null) { Require(existing.HufPerUnit == input.HufPerUnit, "A rögzített árfolyam eltér; a historikus árfolyam nem írható felül.", 409); return; }
        store.Add(new ExchangeRate { Company = input.Company, Currency = input.Currency, Date = input.Date, HufPerUnit = input.HufPerUnit }); await store.Save(ct);
    }
    public async Task<CurrencyQuote> Quote(string company, string from, string to, DateOnly asOf, CancellationToken ct)
        => new(from, to, asOf, CurrencyPolicy.CrossRate(await store.Rates(company, ct), from, to, asOf));
    public async Task<IReadOnlyList<AttachmentDto>> Attachments(int invoiceId, CancellationToken ct)
    {
        await Invoice(invoiceId, ct);
        return (await store.Attachments(invoiceId, ct)).Select(MapAttachment).ToArray();
    }
    private static AttachmentDto MapAttachment(InvoiceAttachment x) => new(x.Id, x.FileName, x.ContentType, x.Length, x.Sha256, x.UploadedAt);
    private static AttachmentDraftDto MapDraft(AttachmentDraft x) => new(x.Id, x.SetId, x.FileName, x.ContentType, x.Length, x.Sha256, x.ExpiresAt);
    private static void ValidateAttachment(string name, byte[] content)
    {
        Require(content.Length is > 0 and <= 10 * 1024 * 1024, "A fájl mérete 1 bájt és 10 MB között lehet.");
        Require(name.Length is > 0 and <= 250 && name == Path.GetFileName(name) && !name.Any(char.IsControl) && name.IndexOfAny(['/', '\\', ':']) < 0, "Érvénytelen fájlnév.");
        var extension = Path.GetExtension(name).ToLowerInvariant();
        Require(new[] { ".pdf", ".xlsx", ".xls", ".docx", ".txt", ".csv", ".png", ".jpg", ".jpeg" }.Contains(extension), "Nem engedélyezett fájltípus.");
    }
    public async Task<IReadOnlyList<AttachmentDraftDto>> AttachmentDrafts(Guid setId, CancellationToken ct)
    {
        WorkflowPolicy.CanCreate(user.Role); Require(setId != Guid.Empty, "Érvénytelen csatolmánycsoport.");
        var now = clock.GetUtcNow(); await store.RemoveExpiredAttachmentDrafts(now, ct);
        return (await store.AttachmentDrafts(user.Id, setId, ct)).Select(MapDraft).ToArray();
    }
    public async Task<AttachmentDraftDto> StageAttachment(Guid setId, string name, string? contentType, byte[] content, CancellationToken ct)
    {
        WorkflowPolicy.CanCreate(user.Role); Require(setId != Guid.Empty, "Érvénytelen csatolmánycsoport."); ValidateAttachment(name, content);
        var now = clock.GetUtcNow(); await store.RemoveExpiredAttachmentDrafts(now, ct);
        Require((await store.AttachmentDrafts(user.Id, setId, ct)).Count < 20, "Legfeljebb 20 csatolmány engedélyezett.");
        var draft = new AttachmentDraft
        {
            SetId = setId, Owner = user.Id, FileName = name,
            ContentType = string.IsNullOrWhiteSpace(contentType) || contentType.Length > 100 ? "application/octet-stream" : contentType,
            Content = content, Length = content.Length, Sha256 = Convert.ToHexString(SHA256.HashData(content)),
            CreatedAt = now, ExpiresAt = now.AddHours(24)
        };
        store.Add(draft); await store.Save(ct); return MapDraft(draft);
    }
    public async Task DeleteAttachmentDraft(Guid id, CancellationToken ct)
    {
        WorkflowPolicy.CanCreate(user.Role);
        var draft = await store.AttachmentDraft(id, user.Id, ct) ?? throw new BusinessException("Az ideiglenes csatolmány nem található.", 404);
        store.RemoveAttachmentDraft(draft); await store.Save(ct);
    }
    public async Task<AttachmentDto> Upload(int id, long version, string name, byte[] content, CancellationToken ct)
    {
        var invoice = await Invoice(id, ct); WorkflowPolicy.CanEdit(user.Role, invoice.Status); BillingService.CheckVersion(invoice.Version, version);
        await invoices.EnsureWriteAccess(invoice.Data, ct);
        ValidateAttachment(name, content);
        var existing = await store.Attachments(id, ct); Require(existing.Count < 20, "Legfeljebb 20 csatolmány engedélyezett.");
        var attachment = new InvoiceAttachment { InvoiceId = id, FileName = name, Content = content, Length = content.Length, Sha256 = Convert.ToHexString(SHA256.HashData(content)), UploadedAt = clock.GetUtcNow(), UploadedBy = user.Id };
        store.Add(attachment); Audit(invoice, "AttachmentAdded", $"Csatolmány: {name}; SHA256: {attachment.Sha256}"); await store.Save(ct);
        return MapAttachment(attachment);
    }
    public async Task<InvoiceAttachment> Download(Guid id, CancellationToken ct)
    {
        var attachment = await store.Attachment(id, ct) ?? throw new BusinessException("A csatolmány nem található.", 404);
        await Invoice(attachment.InvoiceId, ct); return attachment;
    }
    public async Task<InvoiceDocument> DownloadInvoiceDocument(int id, CancellationToken ct)
    {
        var invoice = await Invoice(id, ct);
        Require(!string.IsNullOrWhiteSpace(invoice.DocumentNumber), "A számlához nincs bizonylatszám.", 404);
        var stored = (await store.Attachments(id, ct))
            .Where(x => x.ContentType == "application/pdf" || x.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => !string.IsNullOrEmpty(x.ExternalOperationId)).ThenByDescending(x => x.UploadedAt).FirstOrDefault();
        if (stored != null)
        {
            var attachment = await Download(stored.Id, ct);
            return new(attachment.FileName, "application/pdf", attachment.Content);
        }
        var external = documents == null ? null : await documents.Fetch(invoice.Company, invoice.DocumentNumber, ct);
        return external ?? throw new BusinessException("A bizonylat PDF dokumentuma nem található.", 404);
    }
    public async Task DeleteAttachment(Guid id, long version, CancellationToken ct)
    {
        var attachment = await Download(id, ct); var invoice = await Invoice(attachment.InvoiceId, ct);
        WorkflowPolicy.CanEdit(user.Role, invoice.Status); BillingService.CheckVersion(invoice.Version, version);
        await invoices.EnsureWriteAccess(invoice.Data, ct);
        store.RemoveAttachment(attachment); Audit(invoice, "AttachmentRemoved", $"Eltávolított csatolmány: {attachment.FileName}; SHA256: {attachment.Sha256}"); await store.Save(ct);
    }
    public async Task<IReadOnlyList<RuleAuditDto>> RuleHistory(int id, CancellationToken ct)
    {
        _ = await invoices.FindRule(id, ct) ?? throw new BusinessException("A szabály nem található.", 404);
        return (await store.RuleHistory(id, ct)).OrderByDescending(x => x.At).Select(x => new RuleAuditDto(x.At, x.Actor, x.Action, x.Snapshot)).ToArray();
    }
    public async Task ChangeRuleState(int id, RuleStateChange command, CancellationToken ct)
    {
        WorkflowPolicy.CanCreate(user.Role);
        var rule = await invoices.FindRule(id, ct) ?? throw new BusinessException("A szabály nem található.", 404);
        await invoices.EnsureWriteAccess(await RuleInvoice(rule, ct), ct);
        BillingService.CheckVersion(rule.Version, command.Version);
        Require(!rule.Archived && !string.IsNullOrWhiteSpace(command.Reason) && command.EffectiveFrom >= rule.Data.StartDate, "Érvényes dátum és indoklás szükséges.");
        rule.Version++;
        store.Add(new RuleStatusEntry { RuleId = id, Active = command.Active, EffectiveFrom = command.EffectiveFrom, Sequence = rule.Version, Reason = command.Reason });
        store.Add(new RuleAuditEntry { RuleId = id, Actor = user.Id, At = clock.GetUtcNow(), Action = "StatusScheduled", Snapshot = JsonSerializer.Serialize(command) }); await store.Save(ct);
    }
    public async Task ArchiveRule(int id, long version, CancellationToken ct)
    {
        WorkflowPolicy.CanCreate(user.Role);
        var rule = await invoices.FindRule(id, ct) ?? throw new BusinessException("A szabály nem található.", 404);
        await invoices.EnsureWriteAccess(await RuleInvoice(rule, ct), ct);
        BillingService.CheckVersion(rule.Version, version);
        Require(!await invoices.HasGeneratedInvoices(id, ct), "Már számlát generált szabály nem törölhető. Állítsd Disabled állapotba.", 409);
        rule.Archived = true; rule.Version++;
        store.Add(new RuleAuditEntry { RuleId = id, Actor = user.Id, At = clock.GetUtcNow(), Action = "Archived", Snapshot = JsonSerializer.Serialize(rule.Data) }); await store.Save(ct);
    }
    private async Task<InvoiceInput> RuleInvoice(BillingRule rule, CancellationToken ct)
        => rule.Data.Invoice ?? (rule.TemplateInvoiceId is { } id
            ? (await invoices.FindInvoice(id, ct) ?? throw new BusinessException("A szabály sablonszámlája nem található.", 409)).Data
            : throw new BusinessException("A szabályhoz nincs számlaadat.", 409));
}
