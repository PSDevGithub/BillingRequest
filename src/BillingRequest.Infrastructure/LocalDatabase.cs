using Microsoft.Data.Sqlite;
namespace BillingRequest.Infrastructure;

public static class LocalDatabase
{
    public static string ConnectionString(string contentRoot, string profile = "Development")
    {
        if (profile is not ("Development" or "ExportQa")) throw new InvalidOperationException("Ismeretlen helyi adatbázisprofil.");
        var root = new DirectoryInfo(contentRoot);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "BillingRequest.sln"))) root = root.Parent;
        if (root == null) throw new InvalidOperationException("A helyi adatbázis csak a BillingRequest solution alatt hozható létre.");
        for (var current = root; current != null; current = current.Parent)
            if (current.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new InvalidOperationException("Átirányított adatkönyvtár nem engedélyezett.");
        var directory = Path.Combine(root.FullName, ".local");
        if (Directory.Exists(directory) && File.GetAttributes(directory).HasFlag(FileAttributes.ReparsePoint)) throw new InvalidOperationException("Átirányított adatkönyvtár nem engedélyezett.");
        Directory.CreateDirectory(directory);
        // Keep the first prototype database intact; this database uses versioned migrations.
        var file = Path.Combine(directory, profile == "ExportQa" ? "billingrequest.export-qa.db" : "billingrequest.v2.dev.db");
        if (File.Exists(file) && File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint)) throw new InvalidOperationException("Átirányított adatbázis nem engedélyezett.");
        return new SqliteConnectionStringBuilder { DataSource = file, ForeignKeys = true }.ToString();
    }
}
