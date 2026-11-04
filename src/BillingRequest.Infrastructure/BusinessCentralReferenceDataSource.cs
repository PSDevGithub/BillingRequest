using System.Data;
using System.Globalization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BillingRequest.Application;
using BillingRequest.Contracts;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace BillingRequest.Infrastructure;

public sealed class BusinessCentralReferenceDataSource(HttpClient http, IOptions<ReferenceDataSourceOptions> configured) : IReferenceDataSource
{
    public const string AllowedServer = "syn-prodHu-ondemand.sql.azuresynapse.net";
    public const string AllowedDatabase = "BCSync";
    public const string AllowedIntranetServer = @"10.0.1.19\PSDEV1,15000";
    public const string AllowedIntranetDatabase = "PS_Intranet_Latest";
    private static readonly HashSet<string> AllowedCompanies = ["HU_PS", "HU_AAPS", "HU_TSPS"];

    public async Task<ReferenceDataSnapshot> Fetch(CancellationToken ct)
    {
        var options = configured.Value;
        Validate(options);
        var credential = options.Credential.Resolve(options.CredentialPath, ResolvePath);
        var token = await AcquireToken(credential, ct);
        var rows = new List<ReferenceMasterRow>();
        var rates = new List<ReferenceRateRow>();
        var scopes = new List<ReferenceSyncScope>();

        foreach (var company in options.Companies.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            await using var connection = new SqlConnection(new SqlConnectionStringBuilder
            {
                DataSource = $"tcp:{options.Server},1433", InitialCatalog = options.Database, Encrypt = true,
                TrustServerCertificate = true, ConnectTimeout = options.CommandTimeoutSeconds,
                ApplicationIntent = ApplicationIntent.ReadOnly
            }.ConnectionString) { AccessToken = token };
            await connection.OpenAsync(ct);
            await AssertSource(connection, ct);

            await ReadCustomers(connection, company, rows, options.CommandTimeoutSeconds, ct);
            await ReadResources(connection, company, rows, options.CommandTimeoutSeconds, ct);
            await ReadPaymentTerms(connection, company, rows, options.CommandTimeoutSeconds, ct);
            if (company == "HU_PS")
            {
                await ReadBudgets(connection, company, rows, options.CommandTimeoutSeconds, ct);
                await ReadUnits(connection, company, rows, options.CommandTimeoutSeconds, ct);
            }
            await ReadRates(connection, company, rates, options.CommandTimeoutSeconds, ct);
            scopes.AddRange(new[] { MasterDataKind.Customer, MasterDataKind.Resource, MasterDataKind.PaymentTerm }
                .Select(kind => new ReferenceSyncScope(kind, company)));
            if (company == "HU_PS") scopes.AddRange([new(MasterDataKind.Budget, company), new(MasterDataKind.Unit, company)]);
        }
        await ReadJobs(options, rows, scopes, ct);

        return new ReferenceDataSnapshot("BusinessCentral/BCSync", DateTimeOffset.UtcNow, scopes, rows, rates);
    }

    internal static void Validate(ReferenceDataSourceOptions options)
    {
        if (!string.Equals(options.Server, AllowedServer, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(options.Database, AllowedDatabase, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("A Business Central törzsadatforrás címe nincs engedélyezve.");
        if (options.Companies.Length == 0 || options.Companies.Any(x => !AllowedCompanies.Contains(x)))
            throw new InvalidOperationException("Ismeretlen Business Central cégprefix.");
        if (options.CommandTimeoutSeconds is < 10 or > 600) throw new InvalidOperationException("A forrás timeout értéke 10–600 másodperc lehet.");
        if (!options.Credential.HasValues && string.IsNullOrWhiteSpace(options.CredentialPath)) throw new InvalidOperationException("A ReferenceDataSync:Credential nincs beállítva.");
        if (!string.Equals(options.IntranetServer, AllowedIntranetServer, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(options.IntranetDatabase, AllowedIntranetDatabase, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Az Intranet jobforrás címe nincs engedélyezve.");
        if (string.IsNullOrWhiteSpace(options.IntranetConnectionString) && string.IsNullOrWhiteSpace(options.IntranetCredentialPath)) throw new InvalidOperationException("A ReferenceDataSync:IntranetConnectionString nincs beállítva.");
    }

    private async Task<string> AcquireToken(ReferenceCredential credential, CancellationToken ct)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = credential.ClientId, ["client_secret"] = credential.ClientSecret,
            ["scope"] = "https://database.windows.net/.default", ["grant_type"] = "client_credentials"
        });
        using var response = await http.PostAsync($"https://login.microsoftonline.com/{Uri.EscapeDataString(credential.TenantId)}/oauth2/v2.0/token", content, ct);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"A Business Central forrástoken nem kérhető le ({(int)response.StatusCode}).");
        var payload = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: ct);
        return !string.IsNullOrWhiteSpace(payload?.AccessToken) ? payload.AccessToken : throw new InvalidOperationException("A Business Central forrástoken üres.");
    }

    private static async Task AssertSource(SqlConnection connection, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT DB_NAME()";
        if (!string.Equals(Convert.ToString(await command.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture), AllowedDatabase, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Nem engedélyezett Business Central forrásadatbázis.");
    }

    private static async Task ReadCustomers(SqlConnection c, string company, List<ReferenceMasterRow> target, int timeout, CancellationToken ct)
    {
        var sql = $"""SELECT RVLNo,RVLName,RVLAddress,RVLPostCode,RVLLanguageCode,RVLVATBusPostingGroup,RVLVATRegistrationNo,RVLHUNLOCEUVATRegistrationNo,RVLHUNLOCThirdStateTaxID,RVLGlobalDimension2Code,RVLPaymentTermsCode,RVLSystemModifiedAt FROM dbo.[{company}_Customers]""";
        await Read(c, sql, timeout, r => target.Add(new(new MasterDataInput {
            Kind=MasterDataKind.Customer,Company=company,Code=S(r,0),Name=First(S(r,1),S(r,0)),Address=S(r,2),PostCode=S(r,3),LanguageCode=S(r,4),VatPostingGroup=S(r,5),VatNumber=S(r,6),
            EuVatNumber=First(S(r,7),S(r,8)),CustomerDimension=S(r,9),PaymentTerm=S(r,10),Active=true }, D(r,11))), ct);
    }
    private static async Task ReadResources(SqlConnection c, string company, List<ReferenceMasterRow> target, int timeout, CancellationToken ct)
    {
        var sql = $"SELECT RVLNo,RVLName,RVLVATProdPostingGroup,RVLSystemModifiedAt FROM dbo.[{company}_Resources]";
        await Read(c, sql, timeout, r => target.Add(new(new MasterDataInput { Kind=MasterDataKind.Resource,Company=company,Code=S(r,0),Name=First(S(r,1),S(r,0)),VatPostingGroup=S(r,2),Active=true },D(r,3))), ct);
    }
    private static async Task ReadPaymentTerms(SqlConnection c, string company, List<ReferenceMasterRow> target, int timeout, CancellationToken ct)
    {
        var sql = $"SELECT RVLCode,RVLDescription,RVLDueDateCalculation,RVLSystemModifiedAt FROM dbo.[{company}_PaymentTerms]";
        await Read(c, sql, timeout, r => target.Add(new(new MasterDataInput { Kind=MasterDataKind.PaymentTerm,Company=company,Code=S(r,0),Name=First(S(r,1),S(r,0)),NumericValue=Days(S(r,2)),Active=true },D(r,3))), ct);
    }
    private static async Task ReadBudgets(SqlConnection c, string company, List<ReferenceMasterRow> target, int timeout, CancellationToken ct)
    {
        var sql = $"SELECT RVLCode,RVLName,RVLBlocked,RVLSystemModifiedAt FROM dbo.[{company}_DimensionValues] WHERE RVLDimensionCode=N'BUDGET CAT'";
        await Read(c, sql, timeout, r => target.Add(new(new MasterDataInput { Kind=MasterDataKind.Budget,Company=company,Code=S(r,0),Name=First(S(r,1),S(r,0)),Active=!B(r,2) },D(r,3))), ct);
    }
    private static async Task ReadUnits(SqlConnection c, string company, List<ReferenceMasterRow> target, int timeout, CancellationToken ct)
    {
        var sql = $"SELECT RVLCode,RVLDescription,RVLSystemModifiedAt FROM dbo.[{company}_UnitsOfMeasure]";
        await Read(c, sql, timeout, r => target.Add(new(new MasterDataInput { Kind=MasterDataKind.Unit,Company=company,Code=S(r,0),Name=First(S(r,1),S(r,0)),Active=true },D(r,2))), ct);
    }
    private static async Task ReadRates(SqlConnection c, string company, List<ReferenceRateRow> target, int timeout, CancellationToken ct)
    {
        var sql = $"SELECT RVLCurrency_Code,RVLStarting_Date,RVLRelational_Exch_Rate_Amount FROM dbo.[{company}_CurrencyExchangeRates]";
        await Read(c, sql, timeout, r => { var code=S(r,0); var value=M(r,2); if(code.Length>0 && value>0) target.Add(new(company,code,DateOnly.FromDateTime(r.GetDateTime(1)),value)); }, ct);
    }
    private static async Task ReadJobs(ReferenceDataSourceOptions options, List<ReferenceMasterRow> target, List<ReferenceSyncScope> scopes, CancellationToken ct)
    {
        var raw = !string.IsNullOrWhiteSpace(options.IntranetConnectionString)
            ? options.IntranetConnectionString
            : ProtectedReferenceCredential.ReadString(ResolvePath(options.IntranetCredentialPath));
        try
        {
            var builder = new SqlConnectionStringBuilder(raw)
            {
                ApplicationIntent = ApplicationIntent.ReadOnly, ConnectTimeout = options.CommandTimeoutSeconds, Encrypt = false
            };
            if (!string.Equals(builder.DataSource, AllowedIntranetServer, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(builder.InitialCatalog.Trim(), AllowedIntranetDatabase, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Nem engedélyezett Intranet jobforrás.");
            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync(ct);
            await using var command = connection.CreateCommand();
            command.CommandTimeout = options.CommandTimeoutSeconds;
            command.CommandText = """SELECT JobName,JobNumber,JobKey,Partner,Job_PartnerID,manager,Job_ManagerID,SeniorA,Senior_A_ID,Inovice_Responsible,Job_Invoice_Responsible_ID,JobCategory FROM job.view_JobListForBilling WHERE ID_genCountry=1 AND JobCategory IN (N'Chargeable',N'Non Chargeable') AND JobNumber<>N'' AND Status=N'Open' ORDER BY JobNumber""";
            await using var reader = await command.ExecuteReaderAsync(ct);
            var jobs = new List<MasterDataInput>();
            while (await reader.ReadAsync(ct)) jobs.Add(new MasterDataInput
            {
                Kind = MasterDataKind.Job, Code = S(reader,1), Name = First(S(reader,0),S(reader,1)), CustomerCode = S(reader,2), Active = true,
                RegionalManagerName = S(reader,3), RegionalManagerId = V(reader,4), ManagerName = S(reader,5), ManagerId = V(reader,6),
                SeniorName = S(reader,7), SeniorId = V(reader,8), InvoiceResponsibleName = S(reader,9), InvoiceResponsibleId = V(reader,10), JobCategory = S(reader,11)
            });
            foreach (var company in options.Companies.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                target.AddRange(jobs.Select(job => new ReferenceMasterRow(WithCompany(job, company))));
                scopes.Add(new(MasterDataKind.Job, company));
            }
        }
        finally { raw = string.Empty; }
    }
    private static async Task Read(SqlConnection connection, string sql, int timeout, Action<SqlDataReader> map, CancellationToken ct)
    {
        await using var command=connection.CreateCommand(); command.CommandText=sql; command.CommandTimeout=timeout;
        await using var reader=await command.ExecuteReaderAsync(CommandBehavior.Default,ct);
        while(await reader.ReadAsync(ct)) map(reader);
    }
    private static string S(SqlDataReader r,int i)=>r.IsDBNull(i)?"":r.GetString(i).Trim();
    private static string V(SqlDataReader r,int i)=>r.IsDBNull(i)?"":Convert.ToString(r.GetValue(i),CultureInfo.InvariantCulture)?.Trim()??"";
    private static DateTimeOffset? D(SqlDataReader r,int i)=>r.IsDBNull(i)?null:new DateTimeOffset(DateTime.SpecifyKind(r.GetDateTime(i),DateTimeKind.Utc));
    private static bool B(SqlDataReader r,int i)=>!r.IsDBNull(i)&&r.GetBoolean(i);
    private static decimal M(SqlDataReader r,int i)=>r.IsDBNull(i)?0:r.GetDecimal(i);
    private static string First(string first,string second)=>string.IsNullOrWhiteSpace(first)?second:first;
    private static decimal? Days(string value)=>decimal.TryParse(value.Trim().TrimEnd('D','d'),NumberStyles.Number,CultureInfo.InvariantCulture,out var days)?days:null;
    private static string ResolvePath(string path)
    {
        if (Path.IsPathFullyQualified(path)) return path;
        foreach (var start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BillingRequest.sln"))) directory = directory.Parent;
            if (directory is not null) return Path.GetFullPath(path, directory.FullName);
        }
        return Path.GetFullPath(path, AppContext.BaseDirectory);
    }
    private sealed record TokenResponse([property: System.Text.Json.Serialization.JsonPropertyName("access_token")] string AccessToken);

    private static MasterDataInput WithCompany(MasterDataInput source, string company) => new()
    {
        Kind=source.Kind,Company=company,Code=source.Code,Name=source.Name,CustomerCode=source.CustomerCode,JobCategory=source.JobCategory,Active=source.Active,
        ManagerId=source.ManagerId,ManagerName=source.ManagerName,RegionalManagerId=source.RegionalManagerId,RegionalManagerName=source.RegionalManagerName,
        SeniorId=source.SeniorId,SeniorName=source.SeniorName,InvoiceResponsibleId=source.InvoiceResponsibleId,InvoiceResponsibleName=source.InvoiceResponsibleName
    };
}

internal sealed record ReferenceCredential(string TenantId, string ClientId, string ClientSecret);
internal static class ProtectedReferenceCredential
{
    public static ReferenceCredential Read(string path)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("A DPAPI-val védett Business Central hitelesítés Windows hostot igényel.");
        if (!File.Exists(path)) throw new InvalidOperationException("A Windows-védett Business Central hitelesítés nincs beállítva.");
        var cipher=Convert.FromBase64String(File.ReadAllText(path).Trim());
        var clear=ProtectedData.Unprotect(cipher,null,DataProtectionScope.CurrentUser);
        try
        {
            var credential = JsonSerializer.Deserialize<ReferenceCredential>(clear, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new InvalidOperationException("A Business Central hitelesítés üres.");
            if (string.IsNullOrWhiteSpace(credential.TenantId) || string.IsNullOrWhiteSpace(credential.ClientId) || string.IsNullOrWhiteSpace(credential.ClientSecret))
                throw new InvalidOperationException("A Business Central hitelesítés hiányos.");
            return credential;
        }
        finally { CryptographicOperations.ZeroMemory(clear); }
    }
    public static string ReadString(string path)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("A DPAPI-val védett Intranet hitelesítés Windows hostot igényel.");
        if (!File.Exists(path)) throw new InvalidOperationException("A Windows-védett Intranet jobforrás nincs beállítva.");
        var clear = ProtectedData.Unprotect(Convert.FromBase64String(File.ReadAllText(path).Trim()), null, DataProtectionScope.CurrentUser);
        try { return Encoding.UTF8.GetString(clear); }
        finally { CryptographicOperations.ZeroMemory(clear); }
    }
}
