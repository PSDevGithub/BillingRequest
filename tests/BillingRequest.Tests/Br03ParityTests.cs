using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BillingRequest.Tests;

public sealed class Br03ParityTests
{
    [Fact]
    public void UsesSourceCurrencyPrecisionBeforeUnroundedConversion()
    {
        var input = DomainTests.Input();
        input.Currency = "HUF";
        input.AgreementCurrency = "EUR";
        input.ExchangeRate = 400;
        input.Lines[0].Quantity = 1;
        input.Lines[0].UnitPrice = 12.345m;
        input.Lines[0].AdminPercent = 0;

        var line = Assert.Single(InvoicePolicy.Calculate(input).Lines);
        Assert.Equal(12.34m, line.Net);
        Assert.Equal(4938m, line.ConvertedNet);
    }

    [Theory]
    [InlineData(LineKind.Normal, 27, 5)]
    [InlineData(LineKind.OutOfPocket, 27, 5)]
    [InlineData(LineKind.OtherFee, 27, 5)]
    [InlineData(LineKind.Advance, 0, 0)]
    [InlineData(LineKind.Admin, 27, 0)]
    [InlineData(LineKind.Damages, 0, 0)]
    public void CalculatesSupportedLineKinds(LineKind kind, decimal vat, decimal admin)
    {
        var input = DomainTests.Input();
        input.Lines[0].Kind = kind;
        input.Lines[0].VatPercent = vat;
        input.Lines[0].AdminPercent = admin;
        Assert.Equal(20000m, InvoicePolicy.Calculate(input).Net);
    }

    [Fact]
    public void NegativePriceActsAsCreditAndKeepsItsSign()
    {
        var input = DomainTests.Input();
        input.Lines[0].UnitPrice = -10000;
        input.Lines[0].AdminPercent = 0;
        var total = InvoicePolicy.Calculate(input);
        Assert.Equal(-20000m, total.Net);
        Assert.Equal(-5400m, total.Vat);
        Assert.Equal(-25400m, total.Gross);
    }

    [Fact]
    public void CalculatesMixedVatAdminAndFixedFeesInInvoiceCurrency()
    {
        var input = DomainTests.Input();
        input.Currency = input.AgreementCurrency = "EUR";
        input.Lines =
        [
            new() { JobNumber = "J1", Description = "A", Quantity = 1, UnitPrice = 100.005m, VatPercent = 27, AdminPercent = 5 },
            new() { JobNumber = "J2", Description = "B", Quantity = 2, UnitPrice = 10.125m, VatPercent = 5, AdminPercent = 0 }
        ];
        input.FixedAdminCosts = [new() { JobNumber = "J1", NetAmount = 2.345m }];

        var total = InvoicePolicy.Calculate(input);
        Assert.Equal(120.25m, total.Net);
        Assert.Equal(7.34m, total.AdminNet);
        Assert.Equal(29.99m, total.Vat);
        Assert.Equal(157.58m, total.Gross);
    }

    [Theory]
    [InlineData(new int[] { 1, 1, 2, 2 })]
    [InlineData(new int[] { 0, 0, 0, 0 })]
    public void AcceptsLegacyMergeSequences(int[] groups)
    {
        var input = DomainTests.Input();
        input.Lines = groups.Select((group, index) => new LineInput
        {
            JobNumber = "J", Description = $"L{index}", Quantity = 1, UnitPrice = 1, MergeGroup = group
        }).ToList();
        InvoicePolicy.Calculate(input);
    }

    [Theory]
    [InlineData(new int[] { 1, 3 })]
    [InlineData(new int[] { 2, 2 })]
    [InlineData(new int[] { 1, 0 })]
    [InlineData(new int[] { 1, 101 })]
    public void RejectsMergeGapsReorderingAndOutOfRangeValues(int[] groups)
    {
        var input = DomainTests.Input();
        input.Lines = groups.Select((group, index) => new LineInput
        {
            JobNumber = "J", Description = $"L{index}", Quantity = 1, UnitPrice = 1, MergeGroup = group
        }).ToList();
        Assert.Throws<BusinessException>(() => InvoicePolicy.Calculate(input));
    }

    [Fact]
    public void PortsLegacyQuarterlyMonthSelectionAndMonthEndClamping()
    {
        var rule = new RuleInput
        {
            Name = "Régi negyedéves", TemplateInvoiceId = 12345, UseLegacyCalendar = true,
            StartDate = new(2024, 1, 1), EndDate = new(2024, 11, 30), InvoiceDay = 31,
            FrequencyMonths = 3, LegacyFrequencyId = 2, InvoiceMonth = 2, DeadlineFlag = 3
        };
        Assert.Equal(
            new[] { new DateOnly(2024, 2, 29), new(2024, 5, 31), new(2024, 8, 31), new(2024, 11, 30) },
            RecurrencePolicy.Occurrences(rule, new(2023, 12, 1), new(2025, 1, 1)));
    }

    [Fact]
    public void LegacyGenerationIgnoresDeadlineFlagLikeStoredProcedure()
    {
        static RuleInput Rule(int flag) => new()
        {
            Name = "Régi havi", TemplateInvoiceId = 12345, UseLegacyCalendar = true,
            StartDate = new(2026, 12, 1), InvoiceDay = 15, FrequencyMonths = 1,
            LegacyFrequencyId = 1, InvoiceMonth = 1, DeadlineFlag = flag
        };
        var windowFrom = new DateOnly(2026, 12, 1);
        var windowTo = new DateOnly(2027, 2, 28);
        Assert.Equal(RecurrencePolicy.Occurrences(Rule(1), windowFrom, windowTo), RecurrencePolicy.Occurrences(Rule(3), windowFrom, windowTo));
        Assert.Equal(new[] { new DateOnly(2026, 12, 15), new(2027, 1, 15), new(2027, 2, 15) }, RecurrencePolicy.Occurrences(Rule(2), windowFrom, windowTo));
    }

    [Fact]
    public void PeriodicPerformanceCapsAtSixtyDaysAcrossLeapFebruary()
    {
        var end = new DateOnly(2024, 2, 29);
        Assert.Equal(new DateOnly(2024, 4, 29), InvoicePolicy.PeriodicPerformanceDate(new(2024, 2, 1), new(2024, 4, 29), end));
        Assert.Equal(new DateOnly(2024, 4, 29), InvoicePolicy.PeriodicPerformanceDate(new(2024, 2, 1), new(2024, 4, 30), end));
    }

    [Fact]
    public async Task GenerationUsesDocumentedNineDayCatchUpBoundary()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var template = (await (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input("BR03 catch-up source"))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        var included = new RuleInput { Name = "BR03 catch-up included", TemplateInvoiceId = template.Id, StartDate = new(2026, 9, 1), InvoiceDay = 14, CreateDaysBefore = 0 };
        var excluded = new RuleInput { Name = "BR03 catch-up excluded", TemplateInvoiceId = template.Id, StartDate = new(2026, 9, 1), InvoiceDay = 13, CreateDaysBefore = 0 };
        (await client.PostAsJsonAsync("/api/rules", new SaveRule(included, 0))).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/rules", new SaveRule(excluded, 0))).EnsureSuccessStatusCode();

        var result = (await (await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(new(2026, 9, 23)))).Content.ReadFromJsonAsync<GenerationResult>())!;
        var invoice = await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{Assert.Single(result.InvoiceIds)}");
        Assert.Equal(new DateOnly(2026, 9, 14), invoice!.Input.InvoiceDate);
    }

    [Fact]
    public async Task StatusChangeKeepsSavedTotalsAndCalculationVersion()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var created = (await (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input("BR03 versioned"))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        decimal gross;
        string version;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            var stored = await db.Invoices.SingleAsync(x => x.Id == created.Id);
            gross = stored.Totals.Gross;
            version = stored.CalculationVersion;
            Assert.Equal(InvoicePolicy.CalculationVersion, version);
        }

        (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/status", new TransitionRequest(RequestStatus.Approved, created.Version))).EnsureSuccessStatusCode();
        using var verificationScope = factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<BillingDbContext>();
        var approved = await verificationDb.Invoices.SingleAsync(x => x.Id == created.Id);
        Assert.Equal(gross, approved.Totals.Gross);
        Assert.Equal(version, approved.CalculationVersion);
    }
}
