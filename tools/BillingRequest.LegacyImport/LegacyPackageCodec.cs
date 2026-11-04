using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BillingRequest.LegacyImport;

public static class LegacyPackageCodec
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static async Task<(LegacyImportPackage Package, string Hash)> ReadAsync(string path, CancellationToken cancellationToken = default)
    {
        var bytes = await File.ReadAllBytesAsync(path, cancellationToken);
        var package = JsonSerializer.Deserialize<LegacyImportPackage>(bytes, JsonOptions)
            ?? throw new InvalidDataException("Az importcsomag üres vagy nem értelmezhető.");
        return (package, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    public static string HashRow<T>(T row)
        => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(row, JsonOptions)));
}

public sealed record LegacyValidationResult(IReadOnlyList<string> Errors, LegacyReconciliationReport Source)
{
    public bool IsValid => Errors.Count == 0;
}

public sealed record LegacyReconciliationLine(string Company, string Status, string Currency, int Count, decimal Net, decimal Vat, decimal Gross);
public sealed record LegacyReconciliationReport(int Invoices, int Rules, int MasterData, int ExchangeRates, int JobAccess, int ExportBatches, int Attachments, string AttachmentManifestSha256, int Dispatches, IReadOnlyList<LegacyReconciliationLine> Totals);
public sealed record LegacyImportResult(Guid RunId, int Imported, int Unchanged, LegacyReconciliationReport Source, LegacyReconciliationReport Target);

public static class LegacyPackageValidator
{
    public static LegacyValidationResult Validate(LegacyImportPackage package)
    {
        var errors = new List<string>();
        if (package.FormatVersion != "1.0") errors.Add("Csak az 1.0 importformátum támogatott.");
        if (string.IsNullOrWhiteSpace(package.PackageId) || package.PackageId.Length > 200) errors.Add("A packageId kötelező és legfeljebb 200 karakter lehet.");
        if (string.IsNullOrWhiteSpace(package.SourceFingerprint)) errors.Add("A sourceFingerprint kötelező.");

        Unique(package.Invoices, x => x.LegacyId, "invoice", errors);
        Unique(package.Rules, x => x.LegacyId, "rule", errors);
        Unique(package.MasterData, x => x.LegacyId, "masterData", errors);
        Unique(package.ExchangeRates, x => x.LegacyId, "exchangeRate", errors);
        Unique(package.JobAccess, x => x.LegacyId, "jobAccess", errors);
        Unique(package.ExportBatches, x => x.LegacyId, "exportBatch", errors);
        Unique(package.Corrections, x => x.LegacyId, "correction", errors);
        DuplicateNumbers(package.Invoices.Select(x => (x.Number, x.LegacyId)), "invoice", errors);
        DuplicateNumbers(package.Rules.Select(x => (x.Number, x.LegacyId)), "rule", errors);

        var invoiceIds = package.Invoices.Select(x => x.LegacyId).ToHashSet(StringComparer.Ordinal);
        var ruleIds = package.Rules.Select(x => x.LegacyId).ToHashSet(StringComparer.Ordinal);
        var exportIds = package.ExportBatches.Select(x => x.LegacyId).ToHashSet(StringComparer.Ordinal);
        foreach(var correction in package.Corrections)
        {
            if(!invoiceIds.Contains(correction.OriginalInvoiceLegacyId))errors.Add($"correction/{correction.LegacyId}: ismeretlen eredeti form.");
            if(!invoiceIds.Contains(correction.StornoInvoiceLegacyId))errors.Add($"correction/{correction.LegacyId}: ismeretlen storno form.");
            if(correction.NewInvoiceLegacyId is {Length:>0} newId&&!invoiceIds.Contains(newId))errors.Add($"correction/{correction.LegacyId}: ismeretlen new form.");
        }
        foreach (var invoice in package.Invoices)
        {
            if (invoice.Number <= 0) errors.Add($"invoice/{invoice.LegacyId}: a number legyen pozitív.");
            if (invoice.Version < 1) errors.Add($"invoice/{invoice.LegacyId}: a version legyen legalább 1.");
            if (string.IsNullOrWhiteSpace(invoice.Input.Name) || string.IsNullOrWhiteSpace(invoice.Input.Company) || string.IsNullOrWhiteSpace(invoice.Input.CustomerCode)) errors.Add($"invoice/{invoice.LegacyId}: név, cég és ügyfélkód kötelező.");
            if (invoice.Totals is null) errors.Add($"invoice/{invoice.LegacyId}: a történeti totals kötelező.");
            if (invoice.RuleLegacyId is { Length: > 0 } ruleId && !ruleIds.Contains(ruleId)) errors.Add($"invoice/{invoice.LegacyId}: ismeretlen szabályhivatkozás: {ruleId}.");
            if (invoice.ExportBatchLegacyId is { Length: > 0 } exportId && !exportIds.Contains(exportId)) errors.Add($"invoice/{invoice.LegacyId}: ismeretlen exporthivatkozás: {exportId}.");
            Unique(invoice.History, x => x.LegacyId, $"invoiceAudit/{invoice.LegacyId}", errors);
            Unique(invoice.Attachments, x => x.LegacyId, $"attachment/{invoice.LegacyId}", errors);
            Unique(invoice.Dispatches, x => x.LegacyId, $"dispatch/{invoice.LegacyId}", errors);
            foreach (var attachment in invoice.Attachments)
            {
                try
                {
                    var content = Convert.FromBase64String(attachment.Base64Content);
                    var hash = Convert.ToHexString(SHA256.HashData(content));
                    if (!hash.Equals(attachment.Sha256, StringComparison.OrdinalIgnoreCase)) errors.Add($"attachment/{attachment.LegacyId}: hibás SHA-256.");
                }
                catch (FormatException) { errors.Add($"attachment/{attachment.LegacyId}: hibás base64 tartalom."); }
                if (string.IsNullOrWhiteSpace(attachment.FileName)) errors.Add($"attachment/{attachment.LegacyId}: fájlnév kötelező.");
            }
            foreach (var dispatch in invoice.Dispatches)
                if (dispatch.SentAt == default) errors.Add($"dispatch/{dispatch.LegacyId}: csak igazoltan elküldött történeti levél importálható.");
        }
        foreach (var rule in package.Rules)
        {
            if (rule.Number <= 0) errors.Add($"rule/{rule.LegacyId}: a number legyen pozitív.");
            if (string.IsNullOrWhiteSpace(rule.Name) || string.IsNullOrWhiteSpace(rule.Company)) errors.Add($"rule/{rule.LegacyId}: név és cég kötelező.");
            if (rule.TemplateInvoiceLegacyId is { Length: > 0 } invoiceId && !invoiceIds.Contains(invoiceId)) errors.Add($"rule/{rule.LegacyId}: ismeretlen mintaszámla: {invoiceId}.");
            Unique(rule.History, x => x.LegacyId, $"ruleAudit/{rule.LegacyId}", errors);
            Unique(rule.Statuses, x => x.LegacyId, $"ruleStatus/{rule.LegacyId}", errors);
            if (rule.Statuses.GroupBy(x => x.Sequence).Any(x => x.Count() > 1)) errors.Add($"rule/{rule.LegacyId}: ismétlődő állapotsorszám.");
            Unique(rule.Jobs, x => x.LegacyId, $"ruleJob/{rule.LegacyId}", errors);
            foreach(var job in rule.Jobs)
            {
                if(string.IsNullOrWhiteSpace(job.JobNumber)) errors.Add($"ruleJob/{rule.LegacyId}/{job.LegacyId}: a job nem oldható fel.");
                Unique(job.History,x=>x.LegacyId,$"ruleJobHistory/{rule.LegacyId}/{job.LegacyId}",errors);
            }
        }
        foreach (var export in package.ExportBatches)
        {
            try
            {
                var content = Convert.FromBase64String(export.Base64Content);
                var hash = Convert.ToHexString(SHA256.HashData(content));
                if (!hash.Equals(export.Sha256, StringComparison.OrdinalIgnoreCase)) errors.Add($"exportBatch/{export.LegacyId}: hibás SHA-256.");
            }
            catch (FormatException) { errors.Add($"exportBatch/{export.LegacyId}: hibás base64 tartalom."); }
            if (string.IsNullOrWhiteSpace(export.FileName)) errors.Add($"exportBatch/{export.LegacyId}: fájlnév kötelező.");
        }
        return new(errors, Report(package));
    }

    public static LegacyReconciliationReport Report(LegacyImportPackage package)
    {
        var totals = package.Invoices.GroupBy(x => new { x.Input.Company, x.Status, x.Input.Currency })
            .OrderBy(x => x.Key.Company).ThenBy(x => x.Key.Status).ThenBy(x => x.Key.Currency)
            .Select(x => new LegacyReconciliationLine(x.Key.Company, x.Key.Status.ToString(), x.Key.Currency, x.Count(), x.Sum(y => y.Totals.Net), x.Sum(y => y.Totals.Vat), x.Sum(y => y.Totals.Gross))).ToArray();
        var attachmentManifest = ManifestHash(package.Invoices.SelectMany(x => x.Attachments.Select(y => (Key: x.LegacyId + "/" + y.LegacyId, Hash: y.Sha256))));
        return new(package.Invoices.Count, package.Rules.Count, package.MasterData.Count, package.ExchangeRates.Count, package.JobAccess.Count, package.ExportBatches.Count,
            package.Invoices.Sum(x => x.Attachments.Count), attachmentManifest, package.Invoices.Sum(x => x.Dispatches.Count), totals);
    }

    private static void Unique<T>(IEnumerable<T> rows, Func<T, string> key, string type, List<string> errors)
    {
        var values = rows.Select(key).ToArray();
        if (values.Any(string.IsNullOrWhiteSpace)) errors.Add($"{type}: minden legacyId kötelező.");
        foreach (var duplicate in values.Where(x => !string.IsNullOrWhiteSpace(x)).GroupBy(x => x, StringComparer.Ordinal).Where(x => x.Count() > 1)) errors.Add($"{type}: ismétlődő legacyId: {duplicate.Key}.");
    }

    private static void DuplicateNumbers(IEnumerable<(long Number, string LegacyId)> rows, string type, List<string> errors)
    {
        foreach (var duplicate in rows.Where(x => x.Number > 0).GroupBy(x => x.Number).Where(x => x.Count() > 1)) errors.Add($"{type}: ismétlődő number: {duplicate.Key}.");
    }

    public static string ManifestHash(IEnumerable<(string Key, string Hash)> rows)
    {
        var manifest = string.Join("\n", rows.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + ":" + x.Hash.ToUpperInvariant()));
        return Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(manifest)));
    }
}
