using BillingRequest.Contracts;
using BillingRequest.Domain;
namespace BillingRequest.Tests;

public sealed class DomainTests
{
    public static InvoiceInput Input(string name = "Teszt igény") => new()
    {
        Name = name, CustomerCode = "TEST-001", CustomerName = "Teszt ügyfél", InvoiceDate = new(2026, 9, 23),
        ForecastAccepted = true,
        Lines = [new() { JobNumber = "TEST-JOB", Description = "Tanácsadás", Quantity = 2, UnitPrice = 10000, AdminPercent = 5 }]
    };
    [Fact] public void CalculatesNetAdminVatAndGrossOnServer()
    {
        var total = InvoicePolicy.Calculate(Input());
        Assert.Equal(20000m, total.Net); Assert.Equal(1000m, total.AdminNet);
        Assert.Equal(5670m, total.Vat); Assert.Equal(26670m, total.Gross);
        Assert.Equal(new DateOnly(2026, 10, 23), total.DueDate);
    }
    [Theory]
    [InlineData("HUF", 12.5, 12)] [InlineData("HUF", 13.5, 14)]
    [InlineData("EUR", 12.345, 12.34)] [InlineData("EUR", 12.355, 12.36)]
    public void RoundsLikeLegacyServerWithoutFloatingPoint(string currency, decimal input, decimal expected)
        => Assert.Equal(expected, InvoicePolicy.Round(input, currency));
    [Theory]
    [InlineData("2026-01-10", "2026-01-20", "2026-01-31", "2026-01-10")]
    [InlineData("2026-01-10", "2026-02-20", "2026-01-31", "2026-02-20")]
    [InlineData("2026-01-10", "2026-05-20", "2026-01-31", "2026-04-01")]
    [InlineData("2026-01-10", "2026-01-31", "2026-01-31", "2026-01-31")]
    public void PortsPeriodicPerformanceDateBranches(string invoice, string due, string end, string expected)
        => Assert.Equal(DateOnly.Parse(expected), InvoicePolicy.PeriodicPerformanceDate(DateOnly.Parse(invoice), DateOnly.Parse(due), DateOnly.Parse(end)));
    [Fact] public void MonthEndKeepsOriginalAnchorThroughLeapYear()
    {
        var rule = new RuleInput { Name = "Havi", TemplateInvoiceId = 12345, StartDate = new(2024, 1, 31), InvoiceDay = 31 };
        Assert.Equal(new[] { new DateOnly(2024, 1, 31), new(2024, 2, 29), new(2024, 3, 31) }, RecurrencePolicy.Occurrences(rule, new(2024, 1, 1), new(2024, 3, 31)));
    }
    [Fact] public void RespectsRuleValidityAndQuarterlyFrequency()
    {
        var rule = new RuleInput { Name = "Negyedéves", TemplateInvoiceId = 12345, StartDate = new(2026, 1, 20), EndDate = new(2026, 7, 1), InvoiceDay = 15, FrequencyMonths = 3 };
        Assert.Equal(new[] { new DateOnly(2026, 4, 15) }, RecurrencePolicy.Occurrences(rule, new(2026, 1, 1), new(2026, 12, 31)));
    }
    [Theory] [InlineData(UserRole.Assistant)] [InlineData(UserRole.Finance)] [InlineData(UserRole.Dispatch)]
    public void UnprivilegedRolesCannotApprove(UserRole role)
        => Assert.Throws<BusinessException>(() => WorkflowPolicy.CanTransition(role, RequestStatus.Created, RequestStatus.Approved, ""));
    [Theory] [InlineData(RequestStatus.Exported)] [InlineData(RequestStatus.Completed)]
    public void EvenAdministratorCannotFakeExternalCompletion(RequestStatus target)
        => Assert.Throws<BusinessException>(() => WorkflowPolicy.CanTransition(UserRole.Administrator, RequestStatus.Submitted, target, ""));
    [Fact] public void RejectsZeroRateAndEmptyLines()
    {
        var input = Input(); input.ExchangeRate = 0; Assert.Throws<BusinessException>(() => InvoicePolicy.Calculate(input));
        input.ExchangeRate = 1; input.Lines.Clear(); Assert.Throws<BusinessException>(() => InvoicePolicy.Calculate(input));
    }
    [Fact] public void RequiresReasonOnRevert() => Assert.Throws<BusinessException>(() => WorkflowPolicy.CanTransition(UserRole.Administrator, RequestStatus.Submitted, RequestStatus.Reverted, ""));
    [Fact] public void FormatsFormListPeriodLikeLegacy()
    {
        var input=Input();
        Assert.Equal("2026-09-23",InvoicePeriodPolicy.Display(input,new(2026,9,23)));
        input.PeriodicSettlement=true;input.PeriodStart=new(2026,9,1);input.PeriodEnd=new(2026,9,30);
        Assert.Equal("2026-09",InvoicePeriodPolicy.Display(input,new(2026,10,1)));
        input.PeriodEnd=new(2026,11,30);
        Assert.Equal("2026-09 - 2026-11",InvoicePeriodPolicy.Display(input,new(2026,10,1)));
        input.PeriodStart=null;
        Assert.Equal("2026-10-01",InvoicePeriodPolicy.Display(input,new(2026,10,1)));
    }
    [Fact] public void RejectsNonzeroVatForDamages()
    {
        var input = Input(); input.Lines[0].Kind = LineKind.Damages;
        Assert.Throws<BusinessException>(() => InvoicePolicy.Calculate(input));
    }
}
