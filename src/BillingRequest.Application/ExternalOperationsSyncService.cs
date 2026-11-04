using System.Security.Cryptography;
using System.Text.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using static BillingRequest.Domain.InvoicePolicy;

namespace BillingRequest.Application;

public sealed class ExternalOperationsSyncService(IOperationsStore store, IBillingStore invoices, IExternalOperationsSource source, ICurrentUser user, TimeProvider clock, int timeoutSeconds = 30)
{
    public async Task<IntegrationRunDetails> Run(CancellationToken ct)
    {
        Finance();
        var run = new IntegrationRun { SourceSystem = "pending", Status = IntegrationRunStatus.Running, StartedAt = clock.GetUtcNow() };
        store.Add(run); await store.Save(ct);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(timeoutSeconds, 1, 300)));
            var candidates = await invoices.ExternalLedgerCandidates(timeout.Token);
            var snapshot = await source.Fetch(candidates, timeout.Token);
            Require(!string.IsNullOrWhiteSpace(snapshot.SourceSystem) && snapshot.SourceSystem.Length <= 100, "Érvénytelen forrásazonosító.");
            run.SourceSystem = snapshot.SourceSystem.Trim();
            await Apply(snapshot, run, ct);
            run.Status = run.Errors == 0 ? IntegrationRunStatus.Succeeded : IntegrationRunStatus.PartiallySucceeded;
            run.Message = run.Errors == 0 ? "A külső adatok betöltése sikeres." : "A betöltés részben sikeres; a hibás műveletek elkülönítve.";
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            Fail(run, "source", "", "A külső forrás időtúllépés miatt nem válaszolt.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Fail(run, "source", "", exception.Message);
        }
        run.CompletedAt = clock.GetUtcNow(); await store.Save(ct); return await Details(run, ct);
    }

    public async Task<IReadOnlyList<IntegrationRunDto>> Runs(int count, CancellationToken ct)
    { Finance(); return (await store.IntegrationRuns(Math.Clamp(count, 1, 100), ct)).Select(Map).ToArray(); }
    public async Task<IntegrationRunDetails> Details(Guid id, CancellationToken ct)
    { Finance(); return await Details(await store.IntegrationRun(id, ct) ?? throw new BusinessException("A betöltési futás nem található.", 404), ct); }
    private async Task<IntegrationRunDetails> Details(IntegrationRun run, CancellationToken ct)
        => new(Map(run), (await store.IntegrationErrors(run.Id, ct)).Select(x => new IntegrationErrorDto(x.Area, x.OperationId, x.Message)).ToArray());
    private static IntegrationRunDto Map(IntegrationRun x) => new(x.Id, x.SourceSystem, x.Status.ToString(), x.StartedAt, x.CompletedAt, x.LedgerCompleted, x.DocumentsAttached, x.PlanningUpserted, x.Unchanged, x.Errors, x.Message);

    private async Task Apply(ExternalOperationsSnapshot snapshot, IntegrationRun run, CancellationToken ct)
    {
        var ledgerIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in snapshot.Ledger ?? [])
        {
            if (row == null || !ValidOperation(row.OperationId) || !ledgerIds.Add(row.OperationId)) { Error(run, "ledger", row?.OperationId ?? "", "Hiányzó vagy ismételt stabil műveletazonosító."); continue; }
            var invoice = Companies.Contains(row.Company) && !string.IsNullOrWhiteSpace(row.ExternalId) ? await invoices.FindInvoiceByExternalId(row.Company, row.ExternalId, ct) : null;
            if (invoice == null) { Error(run, "ledger", row.OperationId, "Az adott céghez és külső azonosítóhoz nem található igény."); continue; }
            if (string.IsNullOrWhiteSpace(row.DocumentNumber) || row.DocumentNumber.Length > 100) { Error(run, "ledger", row.OperationId, "Érvénytelen bizonylatszám."); continue; }
            var importedDocument = await store.ImportedAttachment(snapshot.SourceSystem, row.OperationId, ct);
            if (importedDocument != null && importedDocument.InvoiceId != invoice.Id) { Error(run, "document", row.OperationId, "A stabil dokumentumazonosító már más igényhez tartozik."); continue; }
            if (invoice.Status == RequestStatus.Completed && invoice.DocumentNumber != row.DocumentNumber) { Error(run, "ledger", row.OperationId, "A már könyvelt igény bizonylatszáma eltér."); continue; }
            if (invoice.Status is not (RequestStatus.Exported or RequestStatus.Completed)) { Error(run, "ledger", row.OperationId, "Csak exportált vagy azonos bizonylattal már könyvelt igény tölthető be."); continue; }
            if (invoice.Status == RequestStatus.Exported)
            {
                invoice.DocumentNumber = row.DocumentNumber; invoice.Status = RequestStatus.Completed;
                Audit(invoice, "LedgerImported", $"{snapshot.SourceSystem}/{row.OperationId}: {row.DocumentNumber}"); run.LedgerCompleted++;
            }
            else run.Unchanged++;
            if (!string.IsNullOrWhiteSpace(row.PdfBase64) || !string.IsNullOrWhiteSpace(row.PdfFileName))
            {
                if (!TryPdf(row, out var name, out var content, out var error)) { Error(run, "document", row.OperationId, error); await store.Save(ct); continue; }
                var existing = importedDocument;
                var hash = Convert.ToHexString(SHA256.HashData(content));
                if (existing == null)
                {
                    store.Add(new InvoiceAttachment { InvoiceId = invoice.Id, FileName = name, ContentType = "application/pdf", Content = content, Length = content.Length, Sha256 = hash, UploadedAt = clock.GetUtcNow(), UploadedBy = $"integration:{snapshot.SourceSystem}", SourceSystem = snapshot.SourceSystem, ExternalOperationId = row.OperationId });
                    Audit(invoice, "ExternalDocumentAttached", $"{snapshot.SourceSystem}/{row.OperationId}; SHA256: {hash}"); run.DocumentsAttached++;
                }
                else if (existing.InvoiceId != invoice.Id || existing.Sha256 != hash) { Error(run, "document", row.OperationId, "A stabil dokumentumazonosító más igényhez vagy eltérő tartalomhoz tartozik."); continue; }
                else run.Unchanged++;
            }
            await store.Save(ct);
        }

        var planningIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in snapshot.Planning ?? [])
        {
            if (row == null || row.Input == null || !ValidOperation(row.OperationId) || !planningIds.Add(row.OperationId)) { Error(run, "planning", row?.OperationId ?? "", "Hiányzó vagy ismételt stabil műveletazonosító."); continue; }
            var input = row.Input;
            if (!ValidForecast(input)) { Error(run, "planning", row.OperationId, "Érvénytelen SeniorPlanning sor."); continue; }
            var existing = await store.ForecastByExternalOperation(snapshot.SourceSystem, row.OperationId, ct);
            var natural = (await store.Forecasts(input.Company, ct)).FirstOrDefault(x => x.Data.JobNumber == input.JobNumber && x.Data.ResourceCode == input.ResourceCode && x.Data.Month == input.Month && x.Data.Currency == input.Currency);
            if (existing == null && natural != null) { Error(run, "planning", row.OperationId, $"A tervezési kulcsot másik forrás kezeli: {natural.SourceSystem}."); continue; }
            if (existing != null && (existing.Data.Company != input.Company || existing.Data.JobNumber != input.JobNumber || existing.Data.ResourceCode != input.ResourceCode || existing.Data.Month != input.Month || existing.Data.Currency != input.Currency)) { Error(run, "planning", row.OperationId, "A stabil műveletazonosító tervezési kulcsa megváltozott."); continue; }
            if (existing?.SourceModifiedAt is { } current && row.ModifiedAt is { } incoming && incoming < current) { Error(run, "planning", row.OperationId, "A forrássor régebbi a betöltött változatnál."); continue; }
            if (existing == null) store.Add(new PlanningForecast { Data = input, SourceSystem = snapshot.SourceSystem, ExternalOperationId = row.OperationId, SourceModifiedAt = row.ModifiedAt, LastSyncedAt = clock.GetUtcNow() });
            else { existing.Data = input; existing.SourceModifiedAt = row.ModifiedAt ?? existing.SourceModifiedAt; existing.LastSyncedAt = clock.GetUtcNow(); }
            run.PlanningUpserted++; await store.Save(ct);
        }
    }

    private void Audit(Invoice invoice, string action, string description)
    {
        invoice.Version++;
        invoice.History.Add(new AuditEntry { InvoiceId = invoice.Id, At = clock.GetUtcNow(), Actor = $"integration:{user.Id}", Action = action, Description = description, Snapshot = JsonSerializer.Serialize(new { invoice.Status, invoice.DocumentNumber, invoice.ExternalId }) });
    }
    private static bool ValidOperation(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 200 && !value.Any(char.IsControl);
    private static bool ValidForecast(ForecastInput x) => Companies.Contains(x.Company) && !string.IsNullOrWhiteSpace(x.JobNumber) && x.JobNumber.Length <= 20 && x.ResourceCode is > 0 and <= 999999 && Currencies.Contains(x.Currency) && x.Month.Day == 1 && x.Month.Year is >= 2000 and <= 2100 && x.Amount is >= -1000000000000 and <= 1000000000000 && x.ActualAmount is >= -1000000000000 and <= 1000000000000;
    private static bool TryPdf(ExternalLedgerRow row, out string name, out byte[] content, out string error)
    {
        name = row.PdfFileName ?? ""; content = []; error = "";
        try { content = Convert.FromBase64String(row.PdfBase64 ?? ""); } catch (FormatException) { error = "A PDF base64 tartalma hibás."; return false; }
        if (name.Length is < 5 or > 250 || name != Path.GetFileName(name) || !name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) || content.Length is < 5 or > 10 * 1024 * 1024 || content[0] != (byte)'%' || content[1] != (byte)'P' || content[2] != (byte)'D' || content[3] != (byte)'F' || content[4] != (byte)'-') { error = "Érvényes, legfeljebb 10 MB-os PDF szükséges."; return false; }
        return true;
    }
    private void Error(IntegrationRun run, string area, string operationId, string message) { run.Errors++; store.Add(new IntegrationError { RunId = run.Id, Area = area, OperationId = operationId, Message = Short(message) }); }
    private void Fail(IntegrationRun run, string area, string operationId, string message) { Error(run, area, operationId, message); run.Status = IntegrationRunStatus.Failed; run.Message = Short(message); }
    private void Finance() => Require(UserRolePolicy.IsAdministrator(user.Role) || user.Role == UserRole.Finance, "Pénzügyi jogosultság szükséges.", 403);
    private static string Short(string value) => value.Length <= 1000 ? value : value[..1000];
}
