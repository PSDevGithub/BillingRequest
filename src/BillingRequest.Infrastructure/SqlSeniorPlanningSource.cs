using System.Data;
using BillingRequest.Application;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace BillingRequest.Infrastructure;

public sealed class SqlSeniorPlanningSource(IOptions<ReferenceDataSourceOptions> configured) : ISeniorPlanningSource
{
    private const string AllowedServer = @"10.0.1.19\PSDEV1,15000";
    private const string AllowedDatabase = "PS_Intranet_Latest";

    public async Task<SeniorPlanningSourceSnapshot> Read(IReadOnlyList<string> jobNumbers, DateOnly from, DateOnly to, string currency, CancellationToken ct)
    {
        var jobs = jobNumbers.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (jobs.Length == 0) return new([], []);
        if (jobs.Length > 200) throw new InvalidOperationException("Legfeljebb 200 Senior Planning job kérdezhető le egyszerre.");
        var options = configured.Value;
        var raw = !string.IsNullOrWhiteSpace(options.IntranetConnectionString)
            ? options.IntranetConnectionString
            : ProtectedReferenceCredential.ReadString(ResolvePath(options.IntranetCredentialPath));
        try
        {
            var builder = new SqlConnectionStringBuilder(raw)
            {
                ApplicationIntent = ApplicationIntent.ReadOnly,
                ConnectTimeout = Math.Clamp(options.CommandTimeoutSeconds, 1, 300),
                Encrypt = false
            };
            if (!string.Equals(builder.DataSource, AllowedServer, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(builder.InitialCatalog.Trim(), AllowedDatabase, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Nem engedélyezett Senior Planning forrás.");

            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync(ct);
            await using var command = connection.CreateCommand();
            command.CommandTimeout = Math.Clamp(options.CommandTimeoutSeconds, 1, 300);
            var parameters = new List<string>(jobs.Length);
            for (var i = 0; i < jobs.Length; i++)
            {
                var name = $"@job{i}";
                parameters.Add(name);
                command.Parameters.Add(new SqlParameter(name, SqlDbType.NVarChar, 20) { Value = jobs[i] });
            }
            command.Parameters.Add(new SqlParameter("@from", SqlDbType.Int) { Value = from.Year * 100 + from.Month });
            command.Parameters.Add(new SqlParameter("@to", SqlDbType.Int) { Value = to.Year * 100 + to.Month });
            var jobFilter = string.Join(',', parameters);
            command.CommandText = $$"""
                SELECT CAST(0 AS bit) IsActual,p.JobNumber,COALESCE(j.JobName,N''),sc.Nav_ResourceCode,sc.Description,
                       p.[Year],p.[Month],COALESCE(p.LCY,0)
                FROM PS_SeniorPlanning.gen.tbl_genSplJobIncomePlan p
                INNER JOIN PS_Intranet_Latest.gen.tbl_genSalesCategory sc ON p.SalesCategoryNo=sc.ID
                LEFT JOIN PS_Intranet_Latest.job.tbl_JobList j ON p.JobKey=j.JobKey
                WHERE p.JobNumber IN ({{jobFilter}}) AND p.[Year]*100+p.[Month] BETWEEN @from AND @to
                UNION ALL
                SELECT CAST(1 AS bit) IsActual,a.JobNumber,COALESCE(j.JobName,N''),a.SalesCategoryNo,COALESCE(sc.Description,N''),
                       a.[Year],a.[Month],COALESCE(a.LCY,0)
                FROM PS_SeniorPlanning.gen.tbl_genSplJobIncomeActual a
                OUTER APPLY (SELECT TOP(1) c.Description FROM PS_Intranet_Latest.gen.tbl_genSalesCategory c WHERE c.Nav_ResourceCode=a.SalesCategoryNo ORDER BY c.ID) sc
                LEFT JOIN PS_Intranet_Latest.job.tbl_JobList j ON a.JobKey=j.JobKey
                WHERE a.JobNumber IN ({{jobFilter}}) AND a.[Year]*100+a.[Month] BETWEEN @from AND @to
                  AND NOT (a.CY=0 AND a.LCY<>0)
                """;
            var rows = new List<SeniorPlanningSourceRow>();
            {
                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    var year = reader.GetInt32(5); var month = reader.GetInt32(6);
                    if (year is < 2000 or > 2100 || month is < 1 or > 12) continue;
                    rows.Add(new(reader.GetString(1).Trim(), reader.GetString(2).Trim(), reader.GetInt32(3), reader.GetString(4).Trim(),
                        new DateOnly(year, month, 1), reader.GetDecimal(7), reader.GetBoolean(0)));
                }
            }
            var rates = new List<SeniorPlanningCurrencyRate>();
            if (!string.Equals(currency, "HUF", StringComparison.OrdinalIgnoreCase))
            {
                await using var rateCommand = connection.CreateCommand();
                rateCommand.CommandTimeout = Math.Clamp(options.CommandTimeoutSeconds, 1, 300);
                rateCommand.CommandText = "SELECT Currency,FromYear,FromMonth,Currency_Rate FROM PS_SeniorPlanning.dbo.tbl_splCurrencyHistory WHERE ID_genCountry=1 AND Currency=@currency AND FromYear*100+FromMonth<=@to ORDER BY FromYear,FromMonth";
                rateCommand.Parameters.Add(new SqlParameter("@currency", SqlDbType.NVarChar, 10) { Value = currency });
                rateCommand.Parameters.Add(new SqlParameter("@to", SqlDbType.Int) { Value = to.Year * 100 + to.Month });
                await using var rateReader = await rateCommand.ExecuteReaderAsync(ct);
                while (await rateReader.ReadAsync(ct))
                {
                    var year=rateReader.GetInt32(1);var month=rateReader.GetInt32(2);var rate=rateReader.GetDecimal(3);
                    if(year is >=2000 and <=2100 && month is >=1 and <=12 && rate>0)rates.Add(new(rateReader.GetString(0).Trim(),new(year,month,1),rate));
                }
            }
            return new(rows, rates);
        }
        finally { raw = string.Empty; }
    }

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
}
