using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using BillingRequest.Api;
using BillingRequest.Contracts;
using BillingRequest.Infrastructure;
using BillingRequest.Domain;
using BillingRequest.LegacyImport;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
namespace BillingRequest.Tests;

public sealed class AuthenticationTests
{
    private const string Issuer = "https://identity.test.invalid";
    private const string Audience = "billing-test";
    private static readonly SymmetricSecurityKey Key = new(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
    private sealed class Factory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection connection = new("Data Source=:memory:");
        private readonly bool useLegacyProfiles;
        private readonly SecurityKey signingKey;
        private readonly bool allowExpiredCertificate;
        public Factory(bool useLegacyProfiles = false, SecurityKey? signingKey = null, bool allowExpiredCertificate = false)
        {
            this.useLegacyProfiles = useLegacyProfiles; this.signingKey = signingKey ?? Key;
            this.allowExpiredCertificate = allowExpiredCertificate; connection.Open();
        }
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("BillingRequest:SettingsProfile", "Sqlite");
            builder.UseSetting("Authentication:Mode", "Bearer");
            builder.UseSetting("Authentication:Authority", Issuer);
            builder.UseSetting("Authentication:Audience", Audience);
            if (allowExpiredCertificate) builder.UseSetting("Authentication:Compatibility:AllowExpiredSigningCertificate", "true");
            if (useLegacyProfiles)
            {
                builder.UseSetting("Authentication:Identity:UseLegacyUserProfiles", "true");
                builder.UseSetting("Authentication:Identity:RequireActiveClaim", "false");
            }
            builder.UseSetting("Authentication:Identity:GroupRoles:billing-admins", "Administrator");
            builder.UseSetting("Authentication:Identity:GroupRoles:billing-finance", "Finance");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<BillingDbContext>();
                services.RemoveAll<DbContextOptions<BillingDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<BillingDbContext>>();
                services.AddDbContext<BillingDbContext>(options => options.UseSqlite(connection));
                services.PostConfigure<JwtBearerOptions>("Bearer", options =>
                {
                    var metadata = new OpenIdConnectConfiguration { Issuer = Issuer };
                    metadata.SigningKeys.Add(signingKey);
                    options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(metadata);
                });
            });
        }
        protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) connection.Dispose(); }
    }
    private static string Token(string kind)
    {
        var signingKey = kind == "signature" ? new SymmetricSecurityKey(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64)) : Key;
        var claims = new List<Claim>();
        if (kind != "subject") claims.Add(new("sub", "jwt-test-user"));
        if (kind == "inactive") claims.Add(new("account_enabled", "false")); else if (kind != "active") claims.Add(new("account_enabled", "true"));
        if (kind != "role") claims.Add(new("groups", "billing-admins")); else claims.Add(new("groups", "unknown-group"));
        if (kind == "ambiguous") claims.Add(new("groups", "billing-finance"));
        claims.Add(new("name", "JWT Test User"));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            kind == "issuer" ? "https://wrong.test.invalid" : Issuer, kind == "audience" ? "wrong-api" : Audience,
            claims, DateTime.UtcNow.AddHours(-2), kind == "expired" ? DateTime.UtcNow.AddHours(-1) : DateTime.UtcNow.AddMinutes(5),
            kind == "unsigned" ? null : new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)));
    }
    private static string Token(SecurityKey signingKey) => new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
        Issuer, Audience,
        [new("sub", "jwt-test-user"), new("account_enabled", "true"), new("groups", "billing-admins"), new("name", "JWT Test User")],
        DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5), new SigningCredentials(signingKey, SecurityAlgorithms.RsaSha256)));
    [Theory]
    [InlineData("valid", HttpStatusCode.OK)]
    [InlineData("signature", HttpStatusCode.Unauthorized)]
    [InlineData("issuer", HttpStatusCode.Unauthorized)]
    [InlineData("audience", HttpStatusCode.Unauthorized)]
    [InlineData("expired", HttpStatusCode.Unauthorized)]
    [InlineData("unsigned", HttpStatusCode.Unauthorized)]
    [InlineData("role", HttpStatusCode.Unauthorized)]
    [InlineData("inactive", HttpStatusCode.Unauthorized)]
    [InlineData("active", HttpStatusCode.Unauthorized)]
    [InlineData("ambiguous", HttpStatusCode.Unauthorized)]
    [InlineData("subject", HttpStatusCode.Unauthorized)]
    [InlineData("missing", HttpStatusCode.Unauthorized)]
    public async Task OnlyValidSignedTokensCanAccessTheApi(string kind, HttpStatusCode expected)
    {
        using var factory = new Factory(); using var client = factory.CreateClient();
        if (kind != "missing") client.DefaultRequestHeaders.Authorization = new("Bearer", Token(kind));
        Assert.Equal(expected, (await client.GetAsync("/api/session")).StatusCode);
    }

    [Fact] public async Task DirectBrowserApiSupportsPreflightAndExposesFileNames()
    {
        using var factory = new Factory(); using var client = factory.CreateClient();
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/reports.xlsx");
        preflight.Headers.Add("Origin", "http://localhost:4200");
        preflight.Headers.Add("Access-Control-Request-Method", "GET");
        preflight.Headers.Add("Access-Control-Request-Headers", "authorization");
        using var allowed = await client.SendAsync(preflight);
        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        Assert.Equal("http://localhost:4200", Assert.Single(allowed.Headers.GetValues("Access-Control-Allow-Origin")));
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:4200");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/session")).StatusCode);
        client.DefaultRequestHeaders.Add("Cookie", ".BillingRequest.Session=obsolete-cookie");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/session")).StatusCode);
        client.DefaultRequestHeaders.Authorization = new("Bearer", Token("valid"));
        using var report = await client.GetAsync("/api/reports.xlsx?from=2026-01-01");
        Assert.Equal(HttpStatusCode.OK, report.StatusCode);
        Assert.Contains("Content-Disposition", string.Join(",", report.Headers.GetValues("Access-Control-Expose-Headers")));
        Assert.NotNull(report.Content.Headers.ContentDisposition);
        foreach (var route in new[] { "/bff/bootstrap", "/login", "/downloads/reports.xlsx" })
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(route)).StatusCode);
    }

    [Fact] public async Task GroupMappingCreatesCanonicalSessionIdentity()
    {
        using var factory = new Factory(); using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", Token("valid"));
        var session = await client.GetFromJsonAsync<SessionDto>("/api/session");
        Assert.NotNull(session); Assert.Equal("JWT Test User", session.Name); Assert.Equal(UserRole.Administrator, session.Role); Assert.False(session.LocalOnly);
    }

    [Fact] public async Task LegacyCompatibilityValidatesSignatureFromPublishedExpiredCertificate()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=expired-legacy-identity", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddYears(-10), DateTimeOffset.UtcNow.AddYears(-5));
        var signingKey = new X509SecurityKey(certificate) { KeyId = "expired-legacy-test" };
        var token = Token(signingKey);

        using (var strictFactory = new Factory(signingKey: signingKey))
        using (var strictClient = strictFactory.CreateClient())
        {
            strictClient.DefaultRequestHeaders.Authorization = new("Bearer", token);
            Assert.Equal(HttpStatusCode.Unauthorized, (await strictClient.GetAsync("/api/session")).StatusCode);
        }
        using (var compatibilityFactory = new Factory(signingKey: signingKey, allowExpiredCertificate: true))
        using (var compatibilityClient = compatibilityFactory.CreateClient())
        {
            compatibilityClient.DefaultRequestHeaders.Authorization = new("Bearer", token);
            Assert.Equal(HttpStatusCode.OK, (await compatibilityClient.GetAsync("/api/session")).StatusCode);
        }
    }

    [Fact] public async Task SignedLegacyTokenUsesImportedBillingRequestProfile()
    {
        using var factory = new Factory(useLegacyProfiles: true); using var client = factory.CreateClient();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            db.UserProfiles.Add(new UserProfile { Subject = "jwt-test-user", DisplayName = "Imported Legacy User", UserName = "legacy.user", Role = UserRole.Dispatch, LegacyUserType = 5, LegacyStaffRole = "Assistant", LastSyncedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }
        client.DefaultRequestHeaders.Authorization = new("Bearer", Token("valid"));
        var session = await client.GetFromJsonAsync<SessionDto>("/api/session");
        Assert.NotNull(session); Assert.Equal("Imported Legacy User", session.Name); Assert.Equal(UserRole.Dispatch, session.Role);
    }

    [Fact] public void MapsLegacyResponsibilityClaimsOnlyAfterIdentityValidation()
    {
        var identity = new ClaimsIdentity([
            new Claim("employee_id", "42"), new Claim("display", "Test Employee"), new Claim("enabled", "1"),
            new Claim("company_groups", "managers"), new Claim("old_type", "3"), new Claim("old_pmsa", "Manager")]);
        var principal = new ClaimsPrincipal(identity);
        var options = new EnterpriseIdentityOptions
        {
            SubjectClaim = "employee_id", DisplayNameClaim = "display", ActiveClaim = "enabled", GroupClaim = "company_groups",
            LegacyUserTypeClaim = "old_type", LegacyStaffRoleClaim = "old_pmsa", GroupRoles = new() { ["managers"] = UserRole.Manager }
        };
        Assert.True(EnterpriseIdentityMapper.TryMap(principal, options, out var error), error);
        Assert.Equal("42", principal.FindFirstValue(BillingClaims.Subject));
        Assert.Equal("Manager", principal.FindFirstValue(BillingClaims.Role));
        Assert.Equal("3", principal.FindFirstValue(BillingClaims.LegacyUserType));
        Assert.Equal("Manager", principal.FindFirstValue(BillingClaims.LegacyStaffRole));
    }

    [Theory]
    [InlineData(null, "Assistant", "", UserRole.Assistant, 1, "Assistant")]
    [InlineData(null, "Senior", "", UserRole.Senior, 2, "Senior")]
    [InlineData(null, "Manager", "", UserRole.Manager, 3, "Manager")]
    [InlineData(null, "Manager", "International Partner", UserRole.Manager, 3, "Partner")]
    [InlineData(null, "Partner", "", UserRole.Supervisor, -1, "MPartner")]
    [InlineData(0, "Assistant", "", UserRole.Administrator, 0, "Assistant")]
    [InlineData(5, "Assistant", "", UserRole.Dispatch, 5, "Assistant")]
    public void LegacyUserImportPreservesRegisteredOverridesAndPmsaDefaults(int? registeredType, string pmsa, string position, UserRole role, int legacyType, string legacyStaffRole)
    {
        var profile = LegacyUserProfileSync.Map(new LegacyUserProfileRow(42, "Test User", "test.user", "test@example.invalid", pmsa, position, registeredType), DateTimeOffset.UtcNow);
        Assert.Equal(role, profile.Role); Assert.Equal(legacyType, profile.LegacyUserType); Assert.Equal(legacyStaffRole, profile.LegacyStaffRole);
    }

    [Fact] public async Task LegacyResolverCreatesCanonicalIdentityFromImportedProfile()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        await using var db = new SqliteBillingDbContext(new DbContextOptionsBuilder<SqliteBillingDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        db.UserProfiles.Add(new UserProfile { Subject = "847", DisplayName = "Legacy Test", UserName = "legacy.test", Role = UserRole.Manager, LegacyUserType = 3, LegacyStaffRole = "Partner", LastSyncedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "847")], "test"));
        var result = await new LegacyUserIdentityResolver(db).Map(principal, new EnterpriseIdentityOptions { UseLegacyUserProfiles = true }, default);
        Assert.True(result.Success, result.Error);
        Assert.Equal("Legacy Test", principal.FindFirstValue(BillingClaims.DisplayName));
        Assert.Equal("Manager", principal.FindFirstValue(BillingClaims.Role));
        Assert.Equal("3", principal.FindFirstValue(BillingClaims.LegacyUserType));
        Assert.Equal("Partner", principal.FindFirstValue(BillingClaims.LegacyStaffRole));
    }
}
