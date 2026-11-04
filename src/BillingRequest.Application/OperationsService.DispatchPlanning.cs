using BillingRequest.Contracts;
using BillingRequest.Domain;
using static BillingRequest.Domain.InvoicePolicy;
namespace BillingRequest.Application;

public sealed partial class OperationsService
{
    public async Task<IReadOnlyList<DispatchDto>> Dispatches(CancellationToken ct)
    {
        Require(UserRolePolicy.IsAdministrator(user.Role) || user.Role is UserRole.Finance or UserRole.Dispatch, "Nincs kézbesítési jogosultság.", 403);
        return (await store.Dispatches(ct)).OrderByDescending(x => x.CreatedAt).Select(MapDispatch).ToArray();
    }
    private static DispatchDto MapDispatch(DispatchMessage x) => new(x.Id, x.InvoiceId, x.Recipient, x.State, x.Attempts, x.LastError, x.CreatedAt, x.Kind, x.NextAttemptAt, x.ProviderMessageId, x.Version);
    public async Task<DispatchDto> QueueMail(DispatchRequest command, CancellationToken ct)
    {
        Finance(); var invoice = await Invoice(command.InvoiceId, ct);
        BillingService.CheckVersion(invoice.Version, command.Version);
        Require(invoice.Status == RequestStatus.Completed && !string.IsNullOrWhiteSpace(invoice.DocumentNumber), "Csak könyvelt bizonylat küldhető.", 409);
        Require(invoice.Data.SendEmailCentrally, "A központi e-mail-küldés nincs bekapcsolva.", 409);
        Require(ValidRecipients(invoice.Data.RecipientEmail), "Érvényes címzett szükséges.");
        Require(!invoice.Data.RecipientEmail.Any(char.IsControl), "Érvénytelen címzett.");
        var key = $"invoice:{invoice.Id}:{invoice.DocumentNumber}";
        var existing = (await store.Dispatches(ct)).FirstOrDefault(x => x.IdempotencyKey == key);
        if (existing != null) return MapDispatch(existing);
        var message = new DispatchMessage { InvoiceId = invoice.Id, Kind = DispatchKind.Invoice, IdempotencyKey = key, Recipient = invoice.Data.RecipientEmail, Subject = $"Számla: {invoice.DocumentNumber}", Body = $"Tisztelt Partnerünk!\n\nBizonylatszám: {invoice.DocumentNumber}\nIgény: {invoice.Name}\n", CreatedAt = clock.GetUtcNow(), Version = 1 };
        store.Add(message); Audit(invoice, "EmailQueued", $"Kézbesítés sorba állítva: {message.Recipient}"); await store.Save(ct); return MapDispatch(message);
    }
    public async Task<DispatchDto> ReconcileDispatch(Guid id, DispatchReconciliation command, CancellationToken ct)
    {
        Finance();
        var message = (await store.Dispatches(ct)).FirstOrDefault(x => x.Id == id) ?? throw new BusinessException("Nincs ilyen üzenet.", 404);
        BillingService.CheckVersion(message.Version, command.Version);
        Require(message.State == DispatchState.Uncertain, "Csak bizonytalan kézbesítés egyeztethető.", 409);
        Require(!string.IsNullOrWhiteSpace(command.Reason) && command.Reason.Length <= 500, "Az egyeztetés indoklása kötelező.");
        message.Version++;
        message.LeaseOwner = null; message.LeaseUntil = null; message.NextAttemptAt = null;
        message.LastError = command.Delivered ? null : $"Kézi egyeztetés: {command.Reason}";
        message.ProviderMessageId = command.Delivered ? command.ProviderMessageId : null;
        message.SentAt = command.Delivered ? clock.GetUtcNow() : null;
        message.State = command.Delivered ? DispatchState.Sent : DispatchState.Failed;
        store.Add(new AuditEntry { InvoiceId = message.InvoiceId, At = clock.GetUtcNow(), Actor = user.Id, Action = "EmailReconciled", Description = $"{message.State}: {command.Reason}; provider: {command.ProviderMessageId}", Snapshot = "{}" });
        await store.Save(ct);
        return MapDispatch(message);
    }
    public async Task MarkPosted(DispatchRequest command, CancellationToken ct)
    {
        Require(UserRolePolicy.IsAdministrator(user.Role) || user.Role == UserRole.Dispatch, "Nincs postázási jogosultság.", 403);
        var invoice = await Invoice(command.InvoiceId, ct); BillingService.CheckVersion(invoice.Version, command.Version);
        Require(invoice.Status == RequestStatus.Completed && invoice.SendByPost && !invoice.Posted, "Az igény nem vár postázásra.", 409);
        invoice.Posted = true; Audit(invoice, "Posted", "Postai kézbesítés rögzítve."); await store.Save(ct);
    }
    public async Task<byte[]> PreparedMail(Guid id, CancellationToken ct)
    {
        Finance(); var message = (await store.Dispatches(ct)).FirstOrDefault(x => x.Id == id) ?? throw new BusinessException("Nincs ilyen üzenet.", 404);
        var invoice = await Invoice(message.InvoiceId, ct);
        var boundary = "BR_" + message.Id.ToString("N");
        var text = new System.Text.StringBuilder();
        var recipients = string.Join(", ", Recipients(message.Recipient));
        text.Append($"To: {recipients}\r\nSubject: =?UTF-8?B?{Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(message.Subject))}?=\r\nMessage-ID: <{message.Id:N}@billingrequest.local>\r\nMIME-Version: 1.0\r\nContent-Type: multipart/mixed; boundary=\"{boundary}\"\r\n\r\n");
        text.Append($"--{boundary}\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Transfer-Encoding: base64\r\n\r\n{Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(message.Body), Base64FormattingOptions.InsertLineBreaks)}\r\n");
        foreach (var metadata in await store.Attachments(invoice.Id, ct))
        {
            var attachment = (await store.Attachment(metadata.Id, ct))!;
            text.Append($"--{boundary}\r\nContent-Type: application/octet-stream\r\nContent-Disposition: attachment; filename*=UTF-8''{Uri.EscapeDataString(attachment.FileName)}\r\nContent-Transfer-Encoding: base64\r\n\r\n{Convert.ToBase64String(attachment.Content, Base64FormattingOptions.InsertLineBreaks)}\r\n");
        }
        text.Append($"--{boundary}--\r\n");
        return System.Text.Encoding.UTF8.GetBytes(text.ToString());
        // Preparing/downloading an email is never recorded as a successful external delivery.
    }
    public async Task SaveForecast(ForecastInput input, CancellationToken ct)
    {
        Finance(); Require(Companies.Contains(input.Company) && !string.IsNullOrWhiteSpace(input.JobNumber) && input.JobNumber.Length <= 20 && input.ResourceCode is > 0 and <= 999999 && Currencies.Contains(input.Currency) && input.Month.Day == 1 && input.Month.Year is >= 2000 and <= 2100 && input.Amount is >= -1000000000000 and <= 1000000000000 && input.ActualAmount is >= -1000000000000 and <= 1000000000000, "Érvénytelen tervezési adat.");
        var existing = (await store.Forecasts(input.Company, ct)).FirstOrDefault(x => x.Data.JobNumber == input.JobNumber && x.Data.ResourceCode == input.ResourceCode && x.Data.Month == input.Month && x.Data.Currency == input.Currency);
        Require(existing == null || existing.SourceSystem == "Manual", "A szinkronizált tervezési adat csak a forrásrendszerből módosítható.", 409);
        if (existing == null) store.Add(new PlanningForecast { Data = input }); else existing.Data = input;
        await store.Save(ct);
    }
    public async Task<IReadOnlyList<ForecastSummary>> Forecast(string company, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var report = await ForecastDetail(company, from, to, ct);
        return report.Series.Select(x => new ForecastSummary(x.JobNumber, x.ResourceCode, x.Currency, x.Budget, x.Actual, x.Remaining)).ToArray();
    }
    public async Task<ForecastReport> ForecastDetail(string company, DateOnly from, DateOnly to, CancellationToken ct)
    {
        Require(Companies.Contains(company), "Ismeretlen számlakibocsátó.");
        Require(to >= from && to.DayNumber - from.DayNumber <= 3660, "Érvénytelen időszak.");
        var entries = (await store.Forecasts(company, ct)).Where(x => x.Data.Month >= from && x.Data.Month <= to);
        if (!UserRolePolicy.IsAdministrator(user.Role) && user.Role != UserRole.Finance)
        {
            var jobs = (await store.Access(ct)).Where(x => x.Subject == user.Id && x.Company == company).Select(x => x.JobNumber).ToHashSet();
            entries = entries.Where(x => jobs.Contains(x.Data.JobNumber));
        }
        var series = entries.GroupBy(x => (x.Data.JobNumber, x.Data.ResourceCode, x.Data.Currency))
            .OrderBy(x => x.Key.JobNumber, StringComparer.Ordinal).ThenBy(x => x.Key.ResourceCode).ThenBy(x => x.Key.Currency, StringComparer.Ordinal)
            .Select(group =>
            {
                var periods = group.GroupBy(x => x.Data.Month).OrderBy(x => x.Key).Select(month => Period(month.Key, month.Sum(x => x.Data.Amount), month.Sum(x => x.Data.ActualAmount))).ToArray();
                var budget = periods.Sum(x => x.Budget); var actual = periods.Sum(x => x.Actual);
                return new ForecastSeries(group.Key.JobNumber, group.Key.ResourceCode, group.Key.Currency, budget, actual, budget - actual, Percentage(actual, budget), periods);
            }).ToArray();
        return new ForecastReport(company, from, to, series);

        static ForecastPeriod Period(DateOnly month, decimal budget, decimal actual) => new(month, budget, actual, budget - actual, Percentage(actual, budget));
        static decimal? Percentage(decimal actual, decimal budget) => budget == 0 ? null : decimal.Round(actual / budget * 100, 2, MidpointRounding.ToEven);
    }
    public async Task<IReadOnlyList<JobAccessInput>> Access(CancellationToken ct)
    { Admin(); return (await store.Access(ct)).Select(x => new JobAccessInput(x.Subject, x.Company, x.JobNumber, x.CanEdit)).ToArray(); }
    public async Task SaveAccess(JobAccessInput input, CancellationToken ct)
    {
        Admin(); Require(!string.IsNullOrWhiteSpace(input.Subject) && input.Subject.Length <= 200 && Companies.Contains(input.Company) && !string.IsNullOrWhiteSpace(input.JobNumber) && input.JobNumber.Length <= 20, "Érvénytelen jobjogosultság.");
        var entity = (await store.Access(ct)).FirstOrDefault(x => x.Subject == input.Subject && x.Company == input.Company && x.JobNumber == input.JobNumber);
        if (entity == null) store.Add(new JobAccess { Subject = input.Subject, Company = input.Company, JobNumber = input.JobNumber, CanEdit = input.CanEdit }); else entity.CanEdit = input.CanEdit;
        await store.Save(ct);
    }
}

