using System.Net;
using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BillingRequest.Tests;

public sealed class DeveloperAdministrationTests
{
    [Fact]
    public async Task AdministratorCannotUseDeveloperAdministration()
    {
        using var factory = new ApiFactory(UserRole.Administrator);
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/developer/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/developer/generation-runs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/developer/audit-log")).StatusCode);
    }

    [Fact]
    public async Task DeveloperCanCreateEditAndDeleteUsersAndKeepsAdministratorRights()
    {
        using var factory = new ApiFactory(UserRole.Developer, "developer-test");
        using var client = factory.CreateClient();
        var input = new SaveUserProfile { Subject = "new-user", DisplayName = "New User", UserName = "new.user", Email = "new.user@example.invalid", Role = UserRole.Assistant };
        var created = await (await client.PostAsJsonAsync("/api/developer/users", input)).Content.ReadFromJsonAsync<UserProfileDto>();
        Assert.NotNull(created); Assert.True(created.RoleManagedManually); Assert.Equal(UserRole.Assistant, created.Role);

        input.Role = UserRole.Finance; input.DisplayName = "Edited User";
        var edited = await (await client.PutAsJsonAsync("/api/developer/users/new-user", input)).Content.ReadFromJsonAsync<UserProfileDto>();
        Assert.Equal(UserRole.Finance, edited!.Role); Assert.Equal("Edited User", edited.DisplayName);
        Assert.Contains((await client.GetFromJsonAsync<List<UserProfileDto>>("/api/developer/users"))!, x => x.Subject == "new-user");
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/developer/users/new-user")).StatusCode);
        Assert.DoesNotContain((await client.GetFromJsonAsync<List<UserProfileDto>>("/api/developer/users"))!, x => x.Subject == "new-user");

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/job-access")).StatusCode);
    }

    [Fact]
    public async Task DirectoryProfilesAreNotListedAsPermissionsAndCanReceiveAndLoseAnOverride()
    {
        using var factory = new ApiFactory(UserRole.Developer, "developer-test");
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            db.UserProfiles.Add(new UserProfile
            {
                Subject = "directory-user", DisplayName = "Directory User", UserName = "directory.user",
                Email = "directory.user@example.invalid", Role = UserRole.Senior, LegacyUserType = 2,
                LegacyStaffRole = "Senior", LastSyncedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }
        using var client = factory.CreateClient();
        Assert.DoesNotContain((await client.GetFromJsonAsync<List<UserProfileDto>>("/api/developer/users"))!, x => x.Subject == "directory-user");

        var input = new SaveUserProfile { Subject = "directory-user", DisplayName = "Directory User", UserName = "directory.user", Email = "directory.user@example.invalid", Role = UserRole.Finance };
        var addResponse = await client.PostAsJsonAsync("/api/developer/users", input); Assert.True(addResponse.IsSuccessStatusCode, await addResponse.Content.ReadAsStringAsync());
        var added = await addResponse.Content.ReadFromJsonAsync<UserProfileDto>();
        Assert.NotNull(added); Assert.True(added.RoleManagedManually); Assert.Equal(UserRole.Finance, added.Role);
        Assert.Contains((await client.GetFromJsonAsync<List<UserProfileDto>>("/api/developer/users"))!, x => x.Subject == "directory-user");

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/developer/users/directory-user")).StatusCode);
        Assert.DoesNotContain((await client.GetFromJsonAsync<List<UserProfileDto>>("/api/developer/users"))!, x => x.Subject == "directory-user");
        await using var verification = factory.Services.CreateAsyncScope();
        var profile = await verification.ServiceProvider.GetRequiredService<BillingDbContext>().UserProfiles.SingleAsync(x => x.Subject == "directory-user");
        Assert.Equal(UserRole.Senior, profile.Role); Assert.Equal(2, profile.LegacyUserType); Assert.False(profile.RoleManagedManually);
    }

    [Fact]
    public async Task ManualGenerationAndFormOpeningAreVisibleInDeveloperLogs()
    {
        using var factory = new ApiFactory(UserRole.Developer, "developer-test");
        using var client = factory.CreateClient();
        var generated = await (await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(new DateOnly(2026, 10, 7)))).Content.ReadFromJsonAsync<GenerationResult>();
        Assert.NotNull(generated); Assert.Equal(0, generated.Created);
        var runs = (await client.GetFromJsonAsync<List<GenerationRunDto>>("/api/developer/generation-runs"))!;
        var run = Assert.Single(runs); Assert.Equal(GenerationRunStatus.Succeeded, run.Status); Assert.Equal("Manual", run.Trigger); Assert.Equal("developer-test", run.Actor);

        var invoice = await (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input("Developer audit form"))).Content.ReadFromJsonAsync<InvoiceDto>();
        Assert.NotNull(invoice);
        (await client.GetAsync($"/api/invoices/{invoice.Id}")).EnsureSuccessStatusCode();
        var audit = (await client.GetFromJsonAsync<PagedResult<AuditLogDto>>("/api/developer/audit-log?page=1&pageSize=100"))!;
        Assert.Contains(audit.Items, x => x.Action == "FormOpened" && x.TargetId == invoice.Id.ToString() && x.StatusCode == 200);
        Assert.Contains(audit.Items, x => x.Action == "FormCreated" && x.StatusCode == 201);
    }
}
