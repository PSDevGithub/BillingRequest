using static BillingRequest.Domain.InvoicePolicy;
namespace BillingRequest.Domain;

public static class LegacyCalendarPolicy
{
    // Literal port of dbo.SpecifingInvoiceDayByRule. Keep its unusual clamping and shift behavior explicit.
    public static DateOnly InvoiceDate(int day, int frequencyId, int frequencyMonths, int deadlineFlag, DateOnly reference, int invoiceMonth)
    {
        Require(day is >= 1 and <= 31 && frequencyId > 0 && frequencyMonths is 1 or 3 or 6 or 12 && deadlineFlag is >= 1 and <= 3 && invoiceMonth is >= 1 and <= 12, "Érvénytelen régi naptárparaméter.");
        day = Math.Min(day, DateTime.DaysInMonth(reference.Year, reference.Month));
        var shift = 0;
        DateOnly date;
        if (frequencyId == 1)
        {
            date = new(reference.Year, reference.Month, day);
            if (date < reference) { shift = 1; date = date.AddMonths(1); }
        }
        else
        {
            date = new DateOnly(reference.Year, ((reference.Month - 1) / 3) * 3 + 1, 1).AddMonths(invoiceMonth - 1).AddDays(day - 1);
            if (date < reference) { shift = frequencyMonths; date = date.AddMonths(shift); }
        }
        return deadlineFlag switch { 1 => date.AddMonths(-shift), 3 => date.AddMonths(shift), _ => date };
    }

    // Literal date-selection rule of dbo.sp_InvoicesFromFirstEnableRules. The procedure accepts
    // DeadlineFlag but does not use it; generation must therefore not shift dates by that flag.
    public static IReadOnlyList<DateOnly> Occurrences(int day, int frequencyMonths, int invoiceMonth, DateOnly from, DateOnly to)
    {
        Require(day is >= 1 and <= 31 && frequencyMonths is 1 or 3 or 6 or 12 && invoiceMonth >= 1 && invoiceMonth <= frequencyMonths,
            "Érvénytelen régi naptárparaméter.");
        Require(to >= from, "A záró dátum nem lehet korábbi a kezdő dátumnál.");

        var result = new List<DateOnly>();
        var month = new DateOnly(from.Year, from.Month, 1);
        while (month <= to)
        {
            // SQL: ((frequency - invoiceMonth) + calendarMonth) / frequency is an integer.
            if (((frequencyMonths - invoiceMonth) + month.Month) % frequencyMonths == 0)
            {
                var date = new DateOnly(month.Year, month.Month, Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month)));
                if (date >= from && date <= to) result.Add(date);
            }
            month = month.AddMonths(1);
        }
        return result;
    }
}
