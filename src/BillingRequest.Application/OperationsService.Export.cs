using System.Globalization;
using System.Security.Cryptography;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using static BillingRequest.Domain.InvoicePolicy;
namespace BillingRequest.Application;

public sealed partial class OperationsService
{
    public async Task<IReadOnlyList<ReExportRow>> ExportInvoices(Guid id, CancellationToken ct)
    {
        Finance();
        return (await invoices.InExportBatch(id, ct)).Select(x => new ReExportRow(x.Id, x.Version, x.Id, x.ExternalId, x.Data.CustomerCode, x.CustomerName)).ToArray();
    }
    public async Task<ExportBatchDto?> ReExport(ReExportRequest request, CancellationToken ct)
    {
        Finance(); Require(request.Invoices is { Count: > 0 and <= 100 } && request.Format is "xlsx" or "csv", "Érvénytelen újraexport kérés.");
        var batch = await store.Export(request.BatchId, ct) ?? throw new BusinessException("Az export nem található.", 404);
        var current = await invoices.InExportBatch(batch.Id, ct);
        Require(request.Invoices.Select(x => x.Id).Distinct().Count() == request.Invoices.Count && current.Select(x => x.Id).ToHashSet().SetEquals(request.Invoices.Select(x => x.Id)), "Az export tartalma megváltozott. Keresd ki újra.", 409);
        var selected = new List<ExportSelection>();
        foreach (var row in request.Invoices)
        {
            var invoice = current.Single(x => x.Id == row.Id); BillingService.CheckVersion(invoice.Version, row.Version);
            Require(invoice.Status == RequestStatus.Exported && string.IsNullOrEmpty(invoice.DocumentNumber), "Könyvelt vagy már módosított igény nem exportálható újra.", 409);
            Require(!string.IsNullOrWhiteSpace(row.Reason) && row.Reason.Length <= 1000, "A módosítás indoklása kötelező.");
            invoice.Status = row.ReExport ? RequestStatus.Submitted : RequestStatus.Created;
            invoice.ExportBatchId = null;
            Audit(invoice, row.ReExport ? "ReExportRequested" : "ExportReverted", $"{batch.FileName}: {row.Reason}");
            if (row.ReExport) selected.Add(new(invoice.Id, invoice.Version));
        }
        if (selected.Count > 0) return await Export(new ExportRequest(selected, request.Format), ct);
        await store.Save(ct); return null;
    }
    public async Task<IReadOnlyList<ExportBatchDto>> Exports(CancellationToken ct)
    { Finance(); return (await store.Exports(ct)).OrderByDescending(x => x.CreatedAt).Select(MapExport).ToArray(); }
    private static ExportBatchDto MapExport(ExportBatch batch) => new(batch.Id, batch.FileName, batch.CreatedAt, batch.InvoiceCount, batch.Sha256);
    public async Task<ExportBatch> ExportFile(Guid id, CancellationToken ct)
    { Finance(); return await store.Export(id, ct) ?? throw new BusinessException("Az export nem található.", 404); }
    public async Task<ExportBatchDto> Export(ExportRequest request, CancellationToken ct) => (await ExportCore(request, false, ct)).Single();
    public Task<IReadOnlyList<ExportBatchDto>> ExportMultiple(ExportRequest request, CancellationToken ct) => ExportCore(request, true, ct);
    private async Task<IReadOnlyList<ExportBatchDto>> ExportCore(ExportRequest request, bool multipleCompanies, CancellationToken ct)
    {
        Finance(); Require(request.Invoices is { Count: > 0 and <= 100 }, "1–100 igény exportálható egyszerre.");
        Require(request.Format is "xlsx" or "csv", "Csak xlsx vagy csv formátum választható.");
        Require(request.Invoices.Select(x => x.Id).Distinct().Count() == request.Invoices.Count, "Ismétlődő igényazonosító.");
        var selected = new List<Invoice>();
        foreach (var selection in request.Invoices)
        {
            var invoice = await Invoice(selection.Id, ct); BillingService.CheckVersion(invoice.Version, selection.Version);
            Require(invoice.Status == RequestStatus.Submitted && !invoice.Data.BlockedExport, "Csak beküldött, nem blokkolt igény exportálható.", 409);
            Require(invoice.Id > 0, "Hiányzó számlasorszám.", 409);
            Require(invoice.Data.Lines.All(x => x.ResourceCode > 0 || x.Kind is LineKind.Advance or LineKind.Admin or LineKind.Damages or LineKind.OutOfPocket), "Az exporthoz minden tétel resource kódja szükséges.");
            selected.Add(invoice);
        }
        Require(multipleCompanies || selected.Select(x => (x.Company, x.FormType)).Distinct().Count() == 1, "Egy exportfájlba egy számlakibocsátó azonos formtípusú igényei kerülhetnek.");
        foreach (var customer in selected.GroupBy(x => (x.Company, x.Data.CustomerCode)))
            Require(customer.Select(x => (x.Data.SendEmailCentrally, x.Data.RecipientEmail, x.Data.PostalAddress, x.Data.SendByPost)).Distinct().Count() == 1, "Azonos ügyfélhez eltérő kézbesítési adatok tartoznak; az export blokkolva.", 409);
        var batches = new List<ExportBatchDto>();
        var dimensions = new Dictionary<(string Company, string Customer), string?>();
        foreach (var company in selected.GroupBy(x => (x.Company, x.FormType)).OrderBy(x => x.Key.Company).ThenBy(x => x.Key.FormType))
        {
            var batch = new ExportBatch { CreatedAt = clock.GetUtcNow(), Actor = user.Id, InvoiceCount = company.Count() };
            var type = company.Key.FormType.ToString().ToUpperInvariant();
            batch.FileName = $"{company.Key.Company}_BR_{type}_{batch.CreatedAt:yyyy_MM_dd_HH_mm_ss}_{batch.Id:N}.{request.Format}";
            var rows = new List<IReadOnlyList<string>>();
            foreach (var invoice in company)
            {
                invoice.ExternalId = $"{invoice.Id}_BILLREQ";
                var rateDate = invoice.Data.PeriodicSettlement ? DateOnly.FromDateTime(clock.GetLocalNow().DateTime) : invoice.Totals.PerformanceDate;
                var hufRate = invoice.Currency == "HUF" ? 1 : CurrencyPolicy.CrossRate(await store.Rates(invoice.Company, ct), invoice.Currency, "HUF", rateDate);
                var customerKey = (invoice.Company, invoice.Data.CustomerCode);
                if (!dimensions.TryGetValue(customerKey, out var dimension))
                {
                    var customer = await store.FindMaster(MasterDataKind.Customer, invoice.Company, invoice.Data.CustomerCode, ct);
                    dimensions[customerKey] = dimension = customer?.Data.CustomerDimension;
                }
                var exportDimension = dimension ?? invoice.Data.CustomerDimension;
                Require(!string.IsNullOrWhiteSpace(exportDimension), "Az exporthoz az ügyfél 2. dimenziókódja szükséges.");
                rows.AddRange(NavisionExportPolicy.Rows(invoice, hufRate, exportDimension));
                invoice.ExportBatchId = batch.Id; invoice.Status = RequestStatus.Exported;
                Audit(invoice, "Exported", $"Export létrehozva: {batch.FileName}");
            }
            batch.Content = request.Format == "xlsx" ? SpreadsheetWriter.Write(rows, "data") : LegacyCsv(rows);
            batch.Sha256 = Convert.ToHexString(SHA256.HashData(batch.Content));
            store.Add(batch); batches.Add(MapExport(batch));
        }
        // Commit all companies, artifacts and status changes together.
        await store.Save(ct); return batches;
    }
    private static byte[] LegacyCsv(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        Require(rows.SelectMany(x => x).All(x => !x.Contains(';') && !x.Contains('\r') && !x.Contains('\n')), "A régi CSV-formátumban pontosvessző vagy sortörés nem szerepelhet mezőben. Válassz XLSX-et.");
        // Angular GenerateCSV used a byte table, including a nonstandard byte for §.
        const string letters = "áéíóöőúüűäÁÉÍÓÖŐÚÜŰÄ§";
        ReadOnlySpan<byte> values = [0xa0, 0x82, 0xa1, 0xa2, 0x94, 0x8b, 0xa3, 0x81, 0xfb, 0x84,
                                     0xb5, 0x90, 0xd6, 0xe0, 0x99, 0x8a, 0xe9, 0x9a, 0xeb, 0x8e, 0xa7];
        var text = string.Join("\r\n", rows.Select(x => string.Join(';', x))) + "\r\n";
        var bytes = new byte[text.Length];
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch is >= ' ' and <= '~' or '\r' or '\n') bytes[i] = (byte)ch;
            else
            {
                var index = letters.IndexOf(ch);
                Require(index >= 0, "A régi CSV karakterkészlete nem tudja ábrázolni valamelyik mezőt. Válassz XLSX-et.");
                bytes[i] = values[index];
            }
        }
        return bytes;
    }
    public async Task ImportLedger(IReadOnlyList<LedgerMatch> matches, CancellationToken ct)
    {
        Finance(); Require(matches is { Count: > 0 and <= 500 }, "1–500 bizonylatkapcsolat adható meg.");
        Require(matches.Select(x => x.InvoiceId).Distinct().Count() == matches.Count, "Ismételt számlaazonosító.");
        foreach (var match in matches)
        {
            var invoice = await Invoice(match.InvoiceId, ct);
            Require(!string.IsNullOrWhiteSpace(match.DocumentNumber) && match.DocumentNumber.Length <= 100 && match.ExternalId == invoice.ExternalId && invoice.ExternalId.Length > 0, "Hibás bizonylathivatkozás.");
            if (invoice.Status == RequestStatus.Completed && invoice.DocumentNumber == match.DocumentNumber) continue;
            BillingService.CheckVersion(invoice.Version, match.Version);
            Require(invoice.Status == RequestStatus.Exported, "Csak exportált igényhez importálható bizonylatszám.", 409);
            invoice.DocumentNumber = match.DocumentNumber; invoice.Status = RequestStatus.Completed;
            Audit(invoice, "LedgerImported", $"Importált bizonylatszám: {match.DocumentNumber}");
        }
        await store.Save(ct);
    }
    public async Task<byte[]> ReportSpreadsheet(DateOnly from, DateOnly to, CancellationToken ct)
    {
        Require(from <= to, "A záró dátum nem lehet korábbi a kezdő dátumnál.");
        return BillingReportWriter.Write(await invoices.Report(from, to, ct));
    }
}
