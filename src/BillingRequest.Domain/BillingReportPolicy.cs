using BillingRequest.Contracts;

namespace BillingRequest.Domain;

public static class BillingReportPolicy
{
    private static readonly TimeZoneInfo BusinessTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    // The legacy report uses the Navision import timestamp, not the VAT date.
    public static DateOnly? CompletionDate(Invoice invoice)
    {
        var entry = invoice.History.Where(x => x.Action == "LedgerImported").OrderBy(x => x.At).FirstOrDefault();
        return entry == null ? null : DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(entry.At, BusinessTimeZone).DateTime);
    }

    public static IReadOnlyList<Invoice> Select(IEnumerable<Invoice> invoices, DateOnly from, DateOnly to) => invoices
        .Where(x => !x.Archived && x.Status == RequestStatus.Completed)
        .Where(x => (x.Data.PeriodicSettlement ? x.Data.PeriodStart : CompletionDate(x)) is { } date && date >= from && date <= to)
        .OrderBy(x => x.Data.PeriodStart).ThenBy(CompletionDate).ThenBy(x => x.Id).ToArray();
}
