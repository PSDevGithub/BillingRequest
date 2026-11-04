using System.Security.Cryptography;
using System.Text.Json;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BillingRequest.LegacyImport;

public sealed class LegacyAttachmentPackage
{
    public string FormatVersion { get; set; } = "1.0";
    public string PackageId { get; set; } = "";
    public string InvoicePackageId { get; set; } = "";
    public DateTimeOffset ExportedAt { get; set; }
    public string SourceFingerprint { get; set; } = "";
    public List<LegacyAttachmentBackfillRow> Attachments { get; set; } = [];
}
public sealed class LegacyAttachmentBackfillRow
{
    public string LegacyId { get; set; } = "";
    public string InvoiceLegacyId { get; set; } = "";
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "application/pdf";
    public string Base64Content { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public DateTimeOffset UploadedAt { get; set; }
    public string UploadedBy { get; set; } = "";
}
public sealed record LegacyAttachmentExportResult(LegacyAttachmentPackage Package, IReadOnlyList<string> Warnings);
public sealed record LegacyAttachmentImportResult(Guid RunId, int Imported, int Unchanged, int Count, string ManifestSha256);

public static class LegacyAttachmentBackfill
{
    private const string Root = @"\\10.0.0.12\ocr\BillingRequests";

    public static async Task<LegacyAttachmentExportResult> ExportAsync(string connectionString, string invoicePackageId, CancellationToken ct = default)
    {
        var package = new LegacyAttachmentPackage { PackageId = "legacy-attachments-" + DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss"), InvoicePackageId = invoicePackageId, ExportedAt = DateTimeOffset.UtcNow };
        var warnings = new List<string>();
        await using var connection = new SqlConnection(connectionString); await connection.OpenAsync(ct);
        package.SourceFingerprint = await Fingerprint(connection, ct);
        await using var command = connection.CreateCommand(); command.CommandText = "SELECT ID,HeaderID,AttachmentURL,CREATED_BY,TS_CREATE FROM dbo.InvoiceAttachments WHERE OBSOLETE=0 ORDER BY HeaderID,ID";
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var id = reader.Int("ID"); var header = reader.Int("HeaderID"); var storedName = Path.GetFileName(reader.Text("AttachmentURL")); var normalized = Normalize(storedName); var directory = Path.Combine(Root, header.ToString());
            if (!Directory.Exists(directory)) { warnings.Add($"attachment/{id}: invoice directory not found"); continue; }
            try
            {
                var originalPath = Path.Combine(directory, storedName); var normalizedPath = Path.Combine(directory, normalized);
                var path = File.Exists(originalPath) ? originalPath : File.Exists(normalizedPath) ? normalizedPath : Directory.EnumerateFiles(directory).FirstOrDefault(x => string.Equals(Normalize(Path.GetFileName(x)), normalized, StringComparison.OrdinalIgnoreCase)) ?? normalizedPath;
                if (!File.Exists(path)) { warnings.Add($"attachment/{id}: content not found"); continue; }
                var content = await File.ReadAllBytesAsync(path, ct);
                package.Attachments.Add(new LegacyAttachmentBackfillRow { LegacyId = id.ToString(), InvoiceLegacyId = header.ToString(), FileName = Path.GetFileName(path), ContentType = ContentType(path), Base64Content = Convert.ToBase64String(content), Sha256 = Convert.ToHexString(SHA256.HashData(content)), UploadedAt = reader.Offset("TS_CREATE"), UploadedBy = reader.NullableInt("CREATED_BY")?.ToString() ?? "legacy-system" });
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException) { warnings.Add($"attachment/{id}: {error.GetType().Name}"); }
        }
        await reader.CloseAsync();
        if (package.SourceFingerprint != await Fingerprint(connection, ct)) throw new InvalidOperationException("A csatolmányjegyzék az export közben megváltozott.");
        return new(package, warnings);
    }

    public static async Task<LegacyAttachmentImportResult> ImportAsync(BillingDbContext db, LegacyAttachmentPackage package, string packageHash, CancellationToken ct = default)
    {
        if (package.FormatVersion != "1.0" || string.IsNullOrWhiteSpace(package.PackageId) || string.IsNullOrWhiteSpace(package.InvoicePackageId)) throw new InvalidDataException("Érvénytelen csatolmánycsomag.");
        foreach (var row in package.Attachments)
        {
            var content = Convert.FromBase64String(row.Base64Content);
            if (!Convert.ToHexString(SHA256.HashData(content)).Equals(row.Sha256, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Hibás csatolmányhash: " + row.LegacyId);
        }
        var prior = await db.LegacyImportRuns.AnyAsync(x => x.PackageId == package.PackageId && x.PackageHash == packageHash && x.Status == LegacyImportStatus.Succeeded, ct);
        var run = new LegacyImportRun { PackageId = package.PackageId, PackageHash = packageHash, Status = LegacyImportStatus.Running, StartedAt = DateTimeOffset.UtcNow, Checkpoint = "validated" };
        db.LegacyImportRuns.Add(run); await db.SaveChangesAsync(ct);
        var existingMaps = await db.LegacyImportMappings.Where(x => x.PackageId == package.PackageId && x.EntityType == "attachment").ToDictionaryAsync(x => x.LegacyId, ct);
        if (prior)
        {
            if (existingMaps.Count != package.Attachments.Count) throw new InvalidOperationException("Hiányos korábbi csatolmányimport.");
            run.Status = LegacyImportStatus.Succeeded; run.CompletedAt = DateTimeOffset.UtcNow; run.Checkpoint = "complete"; run.Unchanged = existingMaps.Count; await db.SaveChangesAsync(ct);
            return new(run.Id, 0, existingMaps.Count, existingMaps.Count, Manifest(package.Attachments));
        }
        var invoiceMaps = await db.LegacyImportMappings.Where(x => x.PackageId == package.InvoicePackageId && x.EntityType == "invoice" && x.TargetLegacyId != null).ToDictionaryAsync(x => x.LegacyId, x => x.TargetLegacyId!.Value, ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        foreach (var row in package.Attachments)
        {
            if (!invoiceMaps.TryGetValue(row.InvoiceLegacyId, out var invoiceId)) throw new InvalidOperationException("Ismeretlen célszámla: " + row.InvoiceLegacyId);
            var id = Guid.NewGuid(); var content = Convert.FromBase64String(row.Base64Content);
            db.Attachments.Add(new InvoiceAttachment { Id = id, InvoiceId = invoiceId, FileName = row.FileName, ContentType = row.ContentType, Content = content, Length = content.LongLength, Sha256 = row.Sha256.ToUpperInvariant(), UploadedAt = row.UploadedAt, UploadedBy = row.UploadedBy, SourceSystem = "LegacyBillingRequest", ExternalOperationId = package.PackageId + ":" + row.LegacyId });
            db.LegacyImportMappings.Add(new LegacyImportMapping { RunId = run.Id, PackageId = package.PackageId, EntityType = "attachment", LegacyId = row.LegacyId, TargetId = id, SourceHash = LegacyPackageCodec.HashRow(row), ImportedAt = DateTimeOffset.UtcNow });
        }
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        run.Status = LegacyImportStatus.Succeeded; run.CompletedAt = DateTimeOffset.UtcNow; run.Checkpoint = "complete"; run.Imported = package.Attachments.Count; run.Message = "Csatolmányimport sikeres."; await db.SaveChangesAsync(ct);
        return new(run.Id, package.Attachments.Count, 0, package.Attachments.Count, Manifest(package.Attachments));
    }

    public static string Manifest(IEnumerable<LegacyAttachmentBackfillRow> rows) => LegacyPackageValidator.ManifestHash(rows.Select(x => (x.InvoiceLegacyId + "/" + x.LegacyId, x.Sha256)));
    private static async Task<string> Fingerprint(SqlConnection connection, CancellationToken ct) { await using var command = connection.CreateCommand(); command.CommandText = "SELECT CONCAT(COUNT_BIG(*),'/',ISNULL(MAX(ID),0),'/',ISNULL(CONVERT(varchar(33),MAX(TS_CREATE),126),'')) FROM dbo.InvoiceAttachments WHERE OBSOLETE=0"; return Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Convert.ToString(await command.ExecuteScalarAsync(ct)) ?? ""))); }
    private static string Normalize(string name) => name.Replace("á", "a").Replace("Á", "a").Replace("é", "e").Replace("É", "e").Replace("í", "i").Replace("Í", "i").Replace("ó", "o").Replace("Ó", "o").Replace("ö", "o").Replace("Ö", "o").Replace("ő", "o").Replace("Ő", "o").Replace("ú", "u").Replace("Ú", "u").Replace("ű", "ü").Replace("Ű", "ü");
    private static string ContentType(string file) => Path.GetExtension(file).ToLowerInvariant() switch { ".pdf" => "application/pdf", ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", _ => "application/octet-stream" };
}
