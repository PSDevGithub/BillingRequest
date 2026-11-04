using BillingRequest.Contracts;
using BillingRequest.Domain;
using static BillingRequest.Domain.InvoicePolicy;

namespace BillingRequest.Application;

public sealed partial class OperationsService
{
    public async Task<SeniorPlanningReport> SeniorPlanning(SeniorPlanningRequest input, CancellationToken ct)
    {
        Require(seniorPlanning != null, "A Senior Planning forrás nincs beállítva.", 503);
        Require(input != null && Companies.Contains(input.Company) && Currencies.Contains(input.Currency), "Érvénytelen Senior Planning kérés.");
        Require(input.Lines is { Count: > 0 and <= 200 } && input.Lines.All(x => x != null && !string.IsNullOrWhiteSpace(x.JobNumber) && x.JobNumber.Length <= 20 && x.ResourceCode is > 0 and <= 999999), "Minden tételhez Job number és Resource code szükséges.");
        var serviceStart = input.PeriodicSettlement ? input.PeriodStart : input.InvoiceDate;
        var serviceEnd = input.PeriodicSettlement ? input.PeriodEnd : input.InvoiceDate;
        Require(serviceStart.HasValue && serviceEnd.HasValue && serviceEnd >= serviceStart, "Érvényes szolgáltatási időszak szükséges.");
        var days = Math.Max(28, serviceEnd.Value.DayNumber - serviceStart.Value.DayNumber);
        var months = (int)Math.Truncate((days % 365) / 31d);
        if (Math.Truncate((days % 365) % 31d) > 0) months++;
        months = Math.Max(1, months);
        var serviceFrom = FirstMonth(serviceStart.Value); var serviceTo = FirstMonth(serviceEnd.Value);
        var actualFrom = FirstMonth(serviceStart.Value.AddMonths(-3 * months));
        var actualTo = FirstMonth(serviceStart.Value.AddMonths(-1));
        var planFrom = FirstMonth(serviceEnd.Value.AddMonths(1));
        var planTo = FirstMonth(serviceEnd.Value.AddMonths(3 * months));

        var requested = input.Lines.GroupBy(x => (Job: x.JobNumber.Trim(), x.ResourceCode), JobResourceComparer.Instance)
            .Select(x => new Requested(x.Key.Job, x.Key.ResourceCode, x.Sum(y => y.InvoiceAmount))).ToArray();
        var snapshot = await seniorPlanning!.Read(requested.Select(x => x.JobNumber).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), actualFrom, planTo, input.Currency, ct);
        var source = snapshot.Rows;
        var fallbackRates = input.Currency == "HUF" || snapshot.Rates.Count>0 ? [] : await store.Rates(input.Company, ct);
        decimal Convert(decimal amount, DateOnly month)
        {
            if(input.Currency=="HUF")return InvoicePolicy.Round(amount,input.Currency);
            var seniorPlanningRate=snapshot.Rates.Where(x=>string.Equals(x.Currency,input.Currency,StringComparison.OrdinalIgnoreCase)&&x.From<=month).OrderByDescending(x=>x.From).FirstOrDefault();
            return seniorPlanningRate is { HufPerUnit:>0 }
                ? InvoicePolicy.Round(amount/seniorPlanningRate.HufPerUnit,input.Currency)
                : InvoicePolicy.Round(amount*CurrencyPolicy.CrossRate(fallbackRates,"HUF",input.Currency,month),input.Currency);
        }
        var values = source.GroupBy(x => (Job: x.JobNumber, x.ResourceCode, x.Month, x.Actual), SourceComparer.Instance)
            .ToDictionary(x => x.Key, x => Convert(x.Sum(y => y.Amount), x.Key.Month), SourceComparer.Instance);
        var jobs = (await store.Jobs(input.Company, requested.Select(x => x.JobNumber).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), ct))
            .ToDictionary(x => x.Data.Code, x => x.Data.Name, StringComparer.OrdinalIgnoreCase);

        var spans = new List<Span>();
        for (var i = 0; i < 3; i++) spans.Add(new("Senior Planning Actual", actualFrom.AddMonths(i * months), actualFrom.AddMonths((i + 1) * months - 1), "ACTUAL"));
        spans.Add(new("Sum Of Net. Amount based on this invoice", serviceFrom, serviceTo, "Inv_SumOfNetAmount"));
        spans.Add(new("Planned period in Senior Planning", serviceFrom, serviceTo, "Invoice period forecast"));
        for (var i = 0; i < 3; i++) spans.Add(new("Senior Planning Forecast", planFrom.AddMonths(i * months), planFrom.AddMonths((i + 1) * months - 1), "PLAN"));
        var columns = spans.Select(x => new SeniorPlanningColumn(x.Group, Period(x.From, x.To), x.Type)).ToArray();
        var requestedAmounts=requested.ToDictionary(x=>(x.JobNumber,x.ResourceCode),x=>x.InvoiceAmount,JobResourceComparer.Instance);
        var rowKeys=source.Where(x=>!x.Actual).Select(x=>(Job:x.JobNumber,x.ResourceCode)).Concat(requested.Select(x=>(Job:x.JobNumber,x.ResourceCode))).Distinct(JobResourceComparer.Instance)
            .OrderBy(x=>x.Job,StringComparer.OrdinalIgnoreCase).ThenBy(x=>x.ResourceCode).ToArray();
        var rows = rowKeys.Select(key =>
        {
            var matching = source.Where(x => string.Equals(x.JobNumber, key.Job, StringComparison.OrdinalIgnoreCase) && x.ResourceCode == key.ResourceCode).ToArray();
            var jobName = matching.Select(x => x.JobName).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? jobs.GetValueOrDefault(key.Job, "");
            var resourceName = matching.Select(x => x.ResourceName).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "";
            var request=new Requested(key.Job,key.ResourceCode,requestedAmounts.GetValueOrDefault((key.Job,key.ResourceCode)));
            var rowValues = spans.Select(span => span.Type switch
            {
                "Inv_SumOfNetAmount" => InvoicePolicy.Round(request.InvoiceAmount, input.Currency),
                "ACTUAL" => Sum(request, span, true),
                _ => Sum(request, span, false)
            }).ToArray();
            return new SeniorPlanningRow(key.Job, jobName, key.ResourceCode, resourceName, rowValues);
        }).ToArray();
        return new(input.Currency, columns, rows);

        decimal Sum(Requested request, Span span, bool actual)
        {
            decimal result = 0;
            for (var month = span.From; month <= span.To; month = month.AddMonths(1))
                if (values.TryGetValue((request.JobNumber, request.ResourceCode, month, actual), out var value)) result += value;
            return InvoicePolicy.Round(result, input.Currency);
        }
        static DateOnly FirstMonth(DateOnly value) => new(value.Year, value.Month, 1);
        static string Period(DateOnly from, DateOnly to) => from == to ? from.ToString("yyyy.MM") : $"{from:yyyy.MM} - {to:yyyy.MM}";
    }

    private sealed record Requested(string JobNumber, int ResourceCode, decimal InvoiceAmount);
    private sealed record Span(string Group, DateOnly From, DateOnly To, string Type);
    private sealed class JobResourceComparer : IEqualityComparer<(string Job, int ResourceCode)>
    {
        public static readonly JobResourceComparer Instance = new();
        public bool Equals((string Job, int ResourceCode) x, (string Job, int ResourceCode) y) => x.ResourceCode == y.ResourceCode && StringComparer.OrdinalIgnoreCase.Equals(x.Job, y.Job);
        public int GetHashCode((string Job, int ResourceCode) obj) => HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Job), obj.ResourceCode);
    }
    private sealed class SourceComparer : IEqualityComparer<(string Job, int ResourceCode, DateOnly Month, bool Actual)>
    {
        public static readonly SourceComparer Instance = new();
        public bool Equals((string Job, int ResourceCode, DateOnly Month, bool Actual) x, (string Job, int ResourceCode, DateOnly Month, bool Actual) y) => x.ResourceCode == y.ResourceCode && x.Month == y.Month && x.Actual == y.Actual && StringComparer.OrdinalIgnoreCase.Equals(x.Job, y.Job);
        public int GetHashCode((string Job, int ResourceCode, DateOnly Month, bool Actual) obj) => HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Job), obj.ResourceCode, obj.Month, obj.Actual);
    }
}
