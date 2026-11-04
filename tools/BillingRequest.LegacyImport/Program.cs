using System.Text.Json;
using BillingRequest.Infrastructure;
using BillingRequest.LegacyImport;
using Microsoft.EntityFrameworkCore;

if (args.Length < 1 || !new[] { "--inspect-legacy", "--profile-legacy", "--quality-legacy", "--export-legacy", "--export-legacy-attachments", "--apply-dev2-attachments", "--export-legacy-users", "--apply-dev2-users", "--repair-billing-details-dev2", "--sync-storno-dev2", "--sync-central-email-dev2", "--validate", "--apply-dev2", "--apply-sqlite", "--report-dev2" }.Contains(args[0]))
{
    Console.Error.WriteLine("Használat: --inspect-legacy | --validate <package.json> | --apply-dev2 <package.json> | --apply-sqlite <package.json> [db-path] | --report-dev2 <package-id>");
    return 2;
}

if(args[0]=="--sync-central-email-dev2")
{
    var legacyConnection=DatabaseTargets.LegacyReadOnly(Environment.GetEnvironmentVariable("BILLINGREQUEST_LEGACY_CONNECTION"));
    var targetConnection=DatabaseTargets.Dev2(Environment.GetEnvironmentVariable("BILLINGREQUEST_DEV2_CONNECTION"));
    await using var target=new SqlServerBillingDbContext(new DbContextOptionsBuilder<SqlServerBillingDbContext>().UseSqlServer(targetConnection).Options);
    await target.Database.OpenConnectionAsync(); await using var identity=target.Database.GetDbConnection().CreateCommand(); identity.CommandText="SELECT DB_NAME()";
    if(!string.Equals(Convert.ToString(await identity.ExecuteScalarAsync()),DatabaseTargets.AllowedDatabase,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Nem engedélyezett céladatbázis.");
    await target.Database.MigrateAsync();
    Console.WriteLine(JsonSerializer.Serialize(await LegacyCentralEmailBackfill.Run(legacyConnection,target),LegacyPackageCodec.JsonOptions)); return 0;
}

if(args[0]=="--sync-storno-dev2")
{
    var legacyConnection=DatabaseTargets.LegacyReadOnly(Environment.GetEnvironmentVariable("BILLINGREQUEST_LEGACY_CONNECTION"));
    var targetConnection=DatabaseTargets.Dev2(Environment.GetEnvironmentVariable("BILLINGREQUEST_DEV2_CONNECTION"));
    await using var target=new SqlServerBillingDbContext(new DbContextOptionsBuilder<SqlServerBillingDbContext>().UseSqlServer(targetConnection).Options);
    await target.Database.OpenConnectionAsync();await using var identity=target.Database.GetDbConnection().CreateCommand();identity.CommandText="SELECT DB_NAME()";
    if(!string.Equals(Convert.ToString(await identity.ExecuteScalarAsync()),DatabaseTargets.AllowedDatabase,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Nem engedélyezett céladatbázis.");
    await target.Database.MigrateAsync();
    Console.WriteLine(JsonSerializer.Serialize(await LegacyStornoBackfill.Run(legacyConnection,target),LegacyPackageCodec.JsonOptions));return 0;
}

if (args[0] == "--repair-billing-details-dev2")
{
    var legacyConnection = DatabaseTargets.LegacyReadOnly(Environment.GetEnvironmentVariable("BILLINGREQUEST_LEGACY_CONNECTION"));
    var targetConnection = DatabaseTargets.Dev2(Environment.GetEnvironmentVariable("BILLINGREQUEST_DEV2_CONNECTION"));
    await using var repairDb = new SqlServerBillingDbContext(new DbContextOptionsBuilder<SqlServerBillingDbContext>().UseSqlServer(targetConnection).Options);
    await repairDb.Database.OpenConnectionAsync();
    await using var command = repairDb.Database.GetDbConnection().CreateCommand(); command.CommandText = "SELECT DB_NAME()";
    if (!string.Equals(Convert.ToString(await command.ExecuteScalarAsync()), DatabaseTargets.AllowedDatabase, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Nem engedélyezett céladatbázis.");
    Console.WriteLine(JsonSerializer.Serialize(await LegacyBillingDetailsRepair.Run(legacyConnection, repairDb), LegacyPackageCodec.JsonOptions));
    return 0;
}

if (args[0] == "--export-legacy-users")
{
    if (args.Length < 2) { Console.Error.WriteLine("Hiányzó felhasználócsomag-fájl."); return 2; }
    var connection = DatabaseTargets.LegacyReadOnly(Environment.GetEnvironmentVariable("BILLINGREQUEST_LEGACY_CONNECTION"));
    var package = await LegacyUserProfileSync.Export(connection);
    var output = Path.GetFullPath(args[1]); Directory.CreateDirectory(Path.GetDirectoryName(output)!);
    await File.WriteAllBytesAsync(output, JsonSerializer.SerializeToUtf8Bytes(package, LegacyPackageCodec.JsonOptions));
    Console.WriteLine(JsonSerializer.Serialize(new { output, users = package.Users.Count }, LegacyPackageCodec.JsonOptions));
    return 0;
}

if (args[0] is "--inspect-legacy" or "--profile-legacy" or "--quality-legacy")
{
    var connection = DatabaseTargets.LegacyReadOnly(Environment.GetEnvironmentVariable("BILLINGREQUEST_LEGACY_CONNECTION"));
    var result = args[0] switch { "--inspect-legacy" => (object)await LegacySourceInspector.InspectAsync(connection), "--profile-legacy" => await LegacySourceInspector.ProfileAsync(connection), _ => await LegacySourceInspector.QualityAsync(connection) };
    Console.WriteLine(JsonSerializer.Serialize(result, LegacyPackageCodec.JsonOptions));
    return 0;
}

if (args[0] == "--export-legacy")
{
    if (args.Length < 2) { Console.Error.WriteLine("Hiányzó kimeneti csomagfájl."); return 2; }
    var connection = DatabaseTargets.LegacyReadOnly(Environment.GetEnvironmentVariable("BILLINGREQUEST_LEGACY_CONNECTION"));
    var result = await LegacySourceExporter.ExportAsync(connection);
    var validation = LegacyPackageValidator.Validate(result.Package);
    if (!validation.IsValid) throw new InvalidDataException(string.Join(Environment.NewLine, validation.Errors));
    var output = Path.GetFullPath(args[1]); Directory.CreateDirectory(Path.GetDirectoryName(output)!);
    await using (var stream = File.Create(output)) await JsonSerializer.SerializeAsync(stream, result.Package, LegacyPackageCodec.JsonOptions);
    await File.WriteAllTextAsync(output + ".warnings.json", JsonSerializer.Serialize(result.Warnings, LegacyPackageCodec.JsonOptions));
    Console.WriteLine(JsonSerializer.Serialize(new { output, result.Package.PackageId, validation.Source, warnings = result.Warnings.Count }, LegacyPackageCodec.JsonOptions));
    return 0;
}

if (args[0] == "--export-legacy-attachments")
{
    if (args.Length < 3) { Console.Error.WriteLine("Hiányzó számlacsomag-azonosító vagy kimeneti fájl."); return 2; }
    var connection = DatabaseTargets.LegacyReadOnly(Environment.GetEnvironmentVariable("BILLINGREQUEST_LEGACY_CONNECTION"));
    var result = await LegacyAttachmentBackfill.ExportAsync(connection, args[1]);
    var output = Path.GetFullPath(args[2]); Directory.CreateDirectory(Path.GetDirectoryName(output)!);
    await using (var stream = File.Create(output)) await JsonSerializer.SerializeAsync(stream, result.Package, LegacyPackageCodec.JsonOptions);
    await File.WriteAllTextAsync(output + ".warnings.json", JsonSerializer.Serialize(result.Warnings, LegacyPackageCodec.JsonOptions));
    Console.WriteLine(JsonSerializer.Serialize(new { output, result.Package.PackageId, attachments = result.Package.Attachments.Count, manifestSha256 = LegacyAttachmentBackfill.Manifest(result.Package.Attachments), warnings = result.Warnings.Count }, LegacyPackageCodec.JsonOptions));
    return 0;
}

if (args.Length < 2) { Console.Error.WriteLine("Hiányzó csomagfájl vagy csomagazonosító."); return 2; }

if (args[0] == "--apply-dev2-attachments")
{
    var bytes = await File.ReadAllBytesAsync(args[1]);
    var package = JsonSerializer.Deserialize<LegacyAttachmentPackage>(bytes, LegacyPackageCodec.JsonOptions) ?? throw new InvalidDataException("Érvénytelen csatolmánycsomag.");
    var connection = DatabaseTargets.Dev2(Environment.GetEnvironmentVariable("BILLINGREQUEST_DEV2_CONNECTION"));
    await using var attachmentDb = new SqlServerBillingDbContext(new DbContextOptionsBuilder<SqlServerBillingDbContext>().UseSqlServer(connection).Options);
    await attachmentDb.Database.OpenConnectionAsync();
    await using var command = attachmentDb.Database.GetDbConnection().CreateCommand(); command.CommandText = "SELECT DB_NAME()";
    if (!string.Equals(Convert.ToString(await command.ExecuteScalarAsync()), DatabaseTargets.AllowedDatabase, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Nem engedélyezett céladatbázis.");
    Console.WriteLine(JsonSerializer.Serialize(await LegacyAttachmentBackfill.ImportAsync(attachmentDb, package, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))), LegacyPackageCodec.JsonOptions));
    return 0;
}

if (args[0] == "--apply-dev2-users")
{
    var bytes = await File.ReadAllBytesAsync(args[1]);
    var package = JsonSerializer.Deserialize<LegacyUserProfilePackage>(bytes, LegacyPackageCodec.JsonOptions) ?? throw new InvalidDataException("Érvénytelen felhasználócsomag.");
    var connection = DatabaseTargets.Dev2(Environment.GetEnvironmentVariable("BILLINGREQUEST_DEV2_CONNECTION"));
    await using var userDb = new SqlServerBillingDbContext(new DbContextOptionsBuilder<SqlServerBillingDbContext>().UseSqlServer(connection).Options);
    await userDb.Database.OpenConnectionAsync();
    await using var command = userDb.Database.GetDbConnection().CreateCommand(); command.CommandText = "SELECT DB_NAME()";
    if (!string.Equals(Convert.ToString(await command.ExecuteScalarAsync()), DatabaseTargets.AllowedDatabase, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Nem engedélyezett céladatbázis.");
    await userDb.Database.MigrateAsync();
    Console.WriteLine(JsonSerializer.Serialize(await LegacyUserProfileSync.Import(userDb, package, bytes), LegacyPackageCodec.JsonOptions));
    return 0;
}

if (args[0] == "--validate")
{
    var (package, hash) = await LegacyPackageCodec.ReadAsync(args[1]);
    var result = LegacyPackageValidator.Validate(package);
    Console.WriteLine(JsonSerializer.Serialize(new { package.PackageId, packageHash = hash, result.IsValid, result.Errors, result.Source }, LegacyPackageCodec.JsonOptions));
    return result.IsValid ? 0 : 1;
}

BillingDbContext db;
if (args[0] == "--apply-sqlite")
{
    var path = args.Length > 2 ? Path.GetFullPath(args[2]) : Path.GetFullPath("legacy-import.db");
    db = new SqliteBillingDbContext(new DbContextOptionsBuilder<SqliteBillingDbContext>().UseSqlite("Data Source=" + path).Options);
}
else
{
    var connection = DatabaseTargets.Dev2(Environment.GetEnvironmentVariable("BILLINGREQUEST_DEV2_CONNECTION"));
    db = new SqlServerBillingDbContext(new DbContextOptionsBuilder<SqlServerBillingDbContext>().UseSqlServer(connection).Options);
}

await using (db)
{
    await db.Database.OpenConnectionAsync();
    if (db.Database.IsSqlServer())
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT DB_NAME()";
        var actual = Convert.ToString(await command.ExecuteScalarAsync());
        if (!string.Equals(actual, DatabaseTargets.AllowedDatabase, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Nem engedélyezett céladatbázis; az import nem indult el.");
        Console.WriteLine("Engedélyezett cél: dev2 / " + actual);
    }
    await db.Database.MigrateAsync();
    var importer = new LegacyImporter(db);
    if (args[0] == "--report-dev2")
    {
        Console.WriteLine(JsonSerializer.Serialize(await importer.TargetReportAsync(args[1]), LegacyPackageCodec.JsonOptions));
        return 0;
    }
    var (package, hash) = await LegacyPackageCodec.ReadAsync(args[1]);
    var result = await importer.ImportAsync(package, hash);
    if (JsonSerializer.Serialize(result.Source, LegacyPackageCodec.JsonOptions) != JsonSerializer.Serialize(result.Target, LegacyPackageCodec.JsonOptions))
        throw new InvalidOperationException("Az import lefutott, de a forrás- és céloldali egyeztetés eltérést mutat.");
    Console.WriteLine(JsonSerializer.Serialize(result, LegacyPackageCodec.JsonOptions));
}
return 0;
