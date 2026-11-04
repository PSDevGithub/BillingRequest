using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
namespace BillingRequest.Api;

public static class DatabaseSetup
{
    public static void AddBillingDatabase(this WebApplicationBuilder builder)
    {
        var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
        if (provider == "Dev2")
        {
            var configured = builder.Configuration.GetConnectionString("BillingRequest");
            if (string.IsNullOrWhiteSpace(configured) && builder.Environment.IsDevelopment()) configured = ReadLocalProtectedDev2Connection(builder.Environment.ContentRootPath);
            if (string.IsNullOrWhiteSpace(configured)) throw new InvalidOperationException("A tesztadatbázis kapcsolata hiányzik az appsettings fájlból.");
            var connection = DatabaseTargets.Dev2(configured);
            builder.Services.AddDbContext<SqlServerBillingDbContext>(options => options.UseSqlServer(connection));
            builder.Services.AddScoped<BillingDbContext>(services => services.GetRequiredService<SqlServerBillingDbContext>());
        }
        else if (provider == "Sqlite")
        {
            if (builder.Configuration.GetSection("ConnectionStrings").GetChildren().Any()) throw new InvalidOperationException("SQLite módban külső connection string nem adható meg.");
            builder.Services.AddDbContext<SqliteBillingDbContext>(options => options.UseSqlite(LocalDatabase.ConnectionString(builder.Environment.ContentRootPath, builder.Configuration["Database:LocalProfile"] ?? "Development")));
            builder.Services.AddScoped<BillingDbContext>(services => services.GetRequiredService<SqliteBillingDbContext>());
        }
        else throw new InvalidOperationException("Ismeretlen adatbázisprofil.");
    }

    private static string ReadLocalProtectedDev2Connection(string contentRoot)
    {
        var root = new DirectoryInfo(contentRoot);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "BillingRequest.sln"))) root = root.Parent;
        var path = root is null ? "" : Path.Combine(root.FullName, ".local", "dev2.connection.dpapi");
        if (!File.Exists(path)) throw new InvalidOperationException("A helyi Windows-védett dev2 kapcsolat nincs beállítva.");
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var powershell = Path.Combine(windows, "System32", "WindowsPowerShell", "v1.0", "powershell.exe");
        var start = new ProcessStartInfo(powershell) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        start.Environment["PSModulePath"] = string.Join(';', Path.Combine(windows, "System32", "WindowsPowerShell", "v1.0", "Modules"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsPowerShell", "Modules"));
        start.ArgumentList.Add("-NoProfile"); start.ArgumentList.Add("-NonInteractive"); start.ArgumentList.Add("-Command");
        start.ArgumentList.Add("& { param([string]$path) $secure=(Get-Content -LiteralPath $path -Raw).Trim() | ConvertTo-SecureString; try { [Console]::Out.Write([Net.NetworkCredential]::new('', $secure).Password) } finally { $secure.Dispose() } }");
        start.ArgumentList.Add(path);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("A Windows-védett dev2 kapcsolat nem oldható fel.");
        var connection = process.StandardOutput.ReadToEnd(); var error = process.StandardError.ReadToEnd(); process.WaitForExit();
        if (process.ExitCode != 0 || string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException("A Windows-védett dev2 kapcsolat nem oldható fel: " + error.Trim());
        return connection;
    }
    public static async Task InitializeBillingDatabase(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        if (db is SqlServerBillingDbContext)
        {
            // Explicit target plus server-side identity check before any schema operation.
            await db.Database.OpenConnectionAsync();
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT DB_NAME()";
            if (!string.Equals(Convert.ToString(await command.ExecuteScalarAsync()), DatabaseTargets.AllowedDatabase, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Nem engedélyezett céladatbázis.");
            if (app.Configuration.GetValue<bool>("Database:ApplyMigrations")) await db.Database.MigrateAsync();
            else if ((await db.Database.GetPendingMigrationsAsync()).Any()) throw new InvalidOperationException("A fejlesztői adatbázis migrációra vár. Database:ApplyMigrations=true szükséges.");
        }
        else if (db is SqliteBillingDbContext) await db.Database.MigrateAsync();
        else await db.Database.EnsureCreatedAsync(); // Isolated test context, never the configured SQL Server.
    }
}
