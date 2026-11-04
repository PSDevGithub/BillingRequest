using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace BillingRequest.Infrastructure;

public static class DatabaseTargets
{
    public const string AllowedDatabase = "BillingRequest_Refactoring";
    public const string LegacyDatabase = "BillingRequest";
    public const string AuthorizedEndpoint = @"10.0.1.17\PSDEV2,15001";
    public static string Dev2(string? connectionString = null)
    {
        var builder = new SqlConnectionStringBuilder(connectionString ?? $"Server=dev2;Initial Catalog={AllowedDatabase};Integrated Security=True;Encrypt=True;TrustServerCertificate=False;Connect Timeout=10");
        var server = builder.DataSource;
        if (server.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase)) server = server[4..];
        if (!new[] { "dev2", "dev2,1433", AuthorizedEndpoint }.Contains(server, StringComparer.OrdinalIgnoreCase) || !string.Equals(builder.InitialCatalog, AllowedDatabase, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Csak a dev2 / BillingRequest_Refactoring adatbázis engedélyezett.");
        if (!string.IsNullOrEmpty(builder.AttachDBFilename) || !string.IsNullOrEmpty(builder.FailoverPartner) || builder.UserInstance)
            throw new InvalidOperationException("Átirányított vagy csatolt adatbázis nem használható.");
        // The user supplied Encrypt=false explicitly for this exact development endpoint.
        // The exception does not apply to other aliases, servers, or databases.
        if ((builder.Encrypt == SqlConnectionEncryptOption.Optional && !string.Equals(server, AuthorizedEndpoint, StringComparison.OrdinalIgnoreCase)) || builder.TrustServerCertificate)
            throw new InvalidOperationException("Titkosított, érvényes tanúsítvánnyal ellenőrzött SQL kapcsolat szükséges.");
        builder.ApplicationName = "BillingRequest Refactoring";
        builder.PersistSecurityInfo = false;
        return builder.ConnectionString;
    }

    public static string LegacyReadOnly(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) throw new InvalidOperationException("A régi adatbázis olvasási kapcsolata nincs beállítva.");
        var builder = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = LegacyDatabase, ApplicationIntent = ApplicationIntent.ReadOnly };
        var server = builder.DataSource;
        if (server.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase)) server = server[4..];
        if (!string.Equals(server, AuthorizedEndpoint, StringComparison.OrdinalIgnoreCase) || !string.Equals(builder.InitialCatalog, LegacyDatabase, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Csak a dev2 / BillingRequest régi adatbázis olvasható.");
        if (!string.IsNullOrEmpty(builder.AttachDBFilename) || !string.IsNullOrEmpty(builder.FailoverPartner) || builder.UserInstance)
            throw new InvalidOperationException("Átirányított vagy csatolt adatbázis nem használható.");
        builder.ApplicationName = "BillingRequest Legacy Read-Only Export";
        builder.PersistSecurityInfo = false;
        return builder.ConnectionString;
    }
}
public sealed class SqliteBillingDbContext(DbContextOptions<SqliteBillingDbContext> options) : BillingDbContext(options);
public sealed class SqlServerBillingDbContext(DbContextOptions<SqlServerBillingDbContext> options) : BillingDbContext(options);

// Factories only generate migration metadata. They never open a connection.
public sealed class SqliteDesignFactory : IDesignTimeDbContextFactory<SqliteBillingDbContext>
{
    public SqliteBillingDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<SqliteBillingDbContext>().UseSqlite().Options);
}
public sealed class SqlServerDesignFactory : IDesignTimeDbContextFactory<SqlServerBillingDbContext>
{
    public SqlServerBillingDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<SqlServerBillingDbContext>().UseSqlServer().Options);
}
