using BillingRequest.Contracts;
using static BillingRequest.Domain.InvoicePolicy;

namespace BillingRequest.Domain;

public static class RecurrencePolicy
{
    public static IReadOnlyList<DateOnly> Preview(RuleInput rule, DateOnly? from = null)
    {
        Validate(rule);
        var start = from ?? rule.StartDate;
        Require(start.Year is >= 2000 and <= 2100, "Érvénytelen előnézeti dátum.");
        return Occurrences(rule, start, start.AddYears(1));
    }
    public static void Validate(RuleInput rule)
    {
        Require(rule != null, "Hiányzó szabályadatok.");
        ValidateObject(rule);
        Require(rule.TemplateInvoiceId is not null || rule.Invoice is not null, "Szabályhoz számlaadat vagy sablonszámla szükséges.");
        Require(rule.FrequencyMonths is 1 or 3 or 6 or 12, "A gyakoriság 1, 3, 6 vagy 12 hónap lehet.");
        Require(rule.StartDate.Year is >= 2000 and <= 2100, "Érvénytelen kezdődátum.");
        Require(rule.EndDate == null || rule.EndDate >= rule.StartDate && rule.EndDate.Value.Year <= 2100, "Érvénytelen záródátum.");
        if (rule.UseLegacyCalendar)
            Require(rule.LegacyFrequencyId > 0 && rule.InvoiceMonth is >= 1 && rule.InvoiceMonth <= rule.FrequencyMonths && rule.DeadlineFlag is >= 1 and <= 3,
                "Érvénytelen régi naptárbeállítás.");
    }

    // Anchor every occurrence to the original day, so February never causes March 31 -> March 28 drift.
    public static IReadOnlyList<DateOnly> Occurrences(RuleInput rule, DateOnly from, DateOnly to)
    {
        Validate(rule);
        Require(to >= from && to.DayNumber - from.DayNumber <= 3660, "Legfeljebb tízéves időablak kérhető.");
        if (rule.UseLegacyCalendar)
        {
            var effectiveFrom = from > rule.StartDate ? from : rule.StartDate;
            var effectiveTo = rule.EndDate is { } end && end < to ? end : to;
            return effectiveTo < effectiveFrom
                ? []
                : LegacyCalendarPolicy.Occurrences(rule.InvoiceDay, rule.FrequencyMonths, rule.InvoiceMonth, effectiveFrom, effectiveTo);
        }
        var dates = new List<DateOnly>();
        var month = new DateOnly(rule.StartDate.Year, rule.StartDate.Month, 1);
        while (month <= to && month.Year <= 2100)
        {
            var date = new DateOnly(month.Year, month.Month, Math.Min(rule.InvoiceDay, DateTime.DaysInMonth(month.Year, month.Month)));
            if (date >= rule.StartDate && date >= from && date <= to && (rule.EndDate == null || date <= rule.EndDate)) dates.Add(date);
            month = month.AddMonths(rule.FrequencyMonths);
        }
        return dates;
    }
}
