using System.Net;
using System.Net.Http.Json;
using BillingRequest.Infrastructure;
using Microsoft.Extensions.Options;

namespace BillingRequest.Tests;

public sealed class BusinessCentralCredentialTests
{
    private sealed class FakeHttp(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => respond(request);
    }
    [Fact]
    public async Task InlineIntranetConnectionPreservesTargetRestrictionWithoutDpapi()
    {
        var source = new SqlSeniorPlanningSource(Options.Create(new ReferenceDataSourceOptions
        {
            IntranetConnectionString = "Server=forbidden.invalid;Database=wrong;User Id=test;Password=private-test-value",
            IntranetCredentialPath = "must-not-be-read"
        }));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => source.Read(
            ["TEST-1"], new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 1), "HUF", default));
        Assert.Contains("Nem engedélyezett Senior Planning forrás", error.Message);
        Assert.DoesNotContain("private-test-value", error.ToString());
    }

    [Fact]
    public async Task InlineDocumentCredentialWorksWithoutDpapiAndUsesStorageToken()
    {
        var calls = 0;
        using var http = new HttpClient(new FakeHttp(async request =>
        {
            calls++;
            if (request.Method == HttpMethod.Post)
            {
                Assert.Equal("login.microsoftonline.com", request.RequestUri!.Host);
                var body = await request.Content!.ReadAsStringAsync();
                Assert.Contains("client_id=document-client", body);
                Assert.Contains("client_secret=test-secret", body);
                Assert.Contains("storage.azure.com", Uri.UnescapeDataString(body));
                return new(HttpStatusCode.OK) { Content = JsonContent.Create(new { access_token = "storage-token", expires_in = 3600 }) };
            }
            Assert.Equal("Bearer storage-token", request.Headers.Authorization?.ToString());
            return new(HttpStatusCode.OK) { Content = new ByteArrayContent("%PDF-test"u8.ToArray()) };
        }));
        var source = new BusinessCentralDocumentSource(http, Options.Create(new ReferenceDataSourceOptions
        {
            DocumentCredential = new() { TenantId = "test-tenant", ClientId = "document-client", ClientSecret = "test-secret" },
            DocumentCredentialPath = "does-not-exist"
        }));
        Assert.NotNull(await source.Fetch("HU_PS", "TEST-1", default));
        Assert.Equal(2, calls);
    }
    [Fact]
    public async Task IncompleteInlineCredentialDoesNotFallBackOrLeakSecret()
    {
        using var http = new HttpClient(new FakeHttp(_ => throw new Exception("Network must not be used")));
        var credential = new BusinessCentralCredential { ClientSecret = "never-display-this" };
        var source = new BusinessCentralDocumentSource(http, Options.Create(new ReferenceDataSourceOptions
        { DocumentCredential = credential, DocumentCredentialPath = "does-not-exist" }));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => source.Fetch("HU_PS", "TEST-1", default));
        Assert.Contains("hiányos", error.Message);
        Assert.DoesNotContain(credential.ClientSecret, error.ToString());
        Assert.DoesNotContain(credential.ClientSecret, credential.ToString());
    }
    [Fact]
    public async Task ReferenceAdapterUsesInlineCredentialBeforeAnyDatabaseConnection()
    {
        var called = false;
        using var http = new HttpClient(new FakeHttp(async request =>
        {
            called = true;
            var body = await request.Content!.ReadAsStringAsync();
            Assert.Contains("client_id=reference-client", body);
            Assert.Contains("database.windows.net", Uri.UnescapeDataString(body));
            return new(HttpStatusCode.Unauthorized);
        }));
        var source = new BusinessCentralReferenceDataSource(http, Options.Create(new ReferenceDataSourceOptions
        {
            Credential = new() { TenantId = "test-tenant", ClientId = "reference-client", ClientSecret = "test-secret" },
            IntranetCredentialPath = "unused-because-token-request-fails"
        }));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => source.Fetch(default));
        Assert.True(called);
        Assert.Contains("401", error.Message);
    }
}
