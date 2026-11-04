using BillingRequest.Application;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
namespace BillingRequest.Tests;

public sealed class PersistenceTests
{
    private sealed class User : ICurrentUser { public string Id => "test"; public UserRole Role => UserRole.Administrator; }
    [Fact] public async Task ActualConcurrentWritersCannotOverwriteEachOther()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<BillingDbContext>().UseSqlite(connection).Options;
        await using var setup = new BillingDbContext(options); await setup.Database.EnsureCreatedAsync();
        var service = new BillingService(new EfBillingStore(setup, new User()), new User(), TimeProvider.System, new EfOperationsStore(setup));
        var created = await service.Create(DomainTests.Input(), default);
        await using var first = new BillingDbContext(options); await using var second = new BillingDbContext(options);
        var firstRow = await first.Invoices.SingleAsync(); var secondRow = await second.Invoices.SingleAsync();
        firstRow.Version++; firstRow.Status = RequestStatus.Approved; await first.SaveChangesAsync();
        secondRow.Version++; secondRow.Status = RequestStatus.Reverted;
        var error = await Assert.ThrowsAsync<BusinessException>(() => new EfBillingStore(second, new User()).Save(default));
        Assert.Equal(409, error.StatusCode);
        await using var verify = new BillingDbContext(options);
        Assert.Equal(RequestStatus.Approved, (await verify.Invoices.SingleAsync(x => x.Id == created.Id)).Status);
    }
    [Fact] public void GeneratesSqlServerSchemaWithoutConnectionOrBusinessLogic()
    {
        using var db = new BillingDbContext(new DbContextOptionsBuilder<BillingDbContext>().UseSqlServer().Options);
        var sql = db.Database.GenerateCreateScript();
        Assert.Contains("CREATE TABLE [Invoices]", sql);
        Assert.Contains("FOREIGN KEY", sql);
        Assert.DoesNotContain("CREATE PROCEDURE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CREATE FUNCTION", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CREATE TRIGGER", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("GETDATE", sql, StringComparison.OrdinalIgnoreCase);
    }
}
