using BillingRequest.Contracts;

namespace BillingRequest.Domain;

public static class InvoicePeriodPolicy
{
    public static string Display(InvoiceInput input, DateOnly performanceDate)
    {
        if (!input.PeriodicSettlement || input.PeriodStart is not { } start || input.PeriodEnd is not { } end)
            return performanceDate.ToString("yyyy-MM-dd");
        var from = start.ToString("yyyy-MM");
        var to = end.ToString("yyyy-MM");
        return from == to ? from : $"{from} - {to}";
    }
}
