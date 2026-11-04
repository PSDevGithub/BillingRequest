using System.ComponentModel.DataAnnotations;
using BillingRequest.Contracts;

namespace BillingRequest.Domain;

public static class InvoicePolicy
{
    public const string CalculationVersion = "BR03-1";
    public static readonly string[] Companies = ["HU_PS", "HU_AAPS", "HU_TSPS"];
    public static readonly string[] Currencies = ["HUF", "CZK", "EUR", "GBP", "USD", "PLN", "RON", "TRY", "CHF"];

    public static InvoiceCalculation Calculate(InvoiceInput input)
    {
        Require(input != null, "Az igény adatai kötelezőek.");
        ValidateObject(input);
        Require(Companies.Contains(input.Company), "Ismeretlen számlakibocsátó.");
        Require(Currencies.Contains(input.Currency) && Currencies.Contains(input.AgreementCurrency), "Ismeretlen pénznem.");
        Require(input.InvoiceDate.Year is >= 2000 and <= 2100, "A számla dátuma 2000–2100 közé essen.");
        Require(input.ExchangeRate is > 0 and <= 1000000, "Az árfolyam legyen pozitív, legfeljebb 1 000 000.");
        Require(input.Currency != input.AgreementCurrency || input.ExchangeRate == 1, "Azonos pénznemhez 1-es árfolyam szükséges.");
        Require(input.Lines is { Count: > 0 and <= 200 }, "1–200 számlatétel szükséges.");
        Require(string.IsNullOrEmpty(input.RecipientEmail) || ValidRecipients(input.RecipientEmail), "Érvénytelen e-mail-cím.");
        Require(!input.SendByPost || !string.IsNullOrWhiteSpace(input.PostalAddress), "Postázáshoz cím szükséges.");
        var due = input.FixedDueDate ?? input.InvoiceDate.AddDays(input.PaymentDays);
        Require(due >= input.InvoiceDate && due <= input.InvoiceDate.AddDays(365), "A fizetési határidő a számla dátumát követő egy éven belül legyen.");
        var performance = input.PerformanceDate ?? input.InvoiceDate;
        if (input.PeriodicSettlement)
        {
            Require(input.PeriodStart.HasValue && input.PeriodEnd.HasValue && input.PeriodStart <= input.PeriodEnd, "Érvényes szolgáltatási időszak szükséges.");
            Require(input.PeriodEnd!.Value.Year is >= 2016 and <= 2100, "Az időszak vége 2016–2100 közé essen.");
            performance = PeriodicPerformanceDate(input.InvoiceDate, due, input.PeriodEnd.Value);
        }
        Require(performance.Year is >= 2000 and <= 2100, "Érvénytelen teljesítési dátum.");
        Require(input.FixedAdminCosts is { Count: <= 200 } && input.AdminVatPercent is >= 0 and <= 100, "Érvénytelen adminisztrációs díj.");
        MergeGroupPolicy.Validate(input.Lines);
        var lines = input.Lines!.Select(line =>
        {
            Require(line != null, "Üres számlatétel nem adható meg.");
            var sourceCurrency = string.IsNullOrEmpty(line.Currency) ? input.AgreementCurrency : line.Currency;
            Require(Currencies.Contains(sourceCurrency), "Ismeretlen tételpénznem.");
            Require(sourceCurrency == input.AgreementCurrency || line.ExchangeRate.HasValue, "Eltérő tételpénznemhez külön árfolyam szükséges.");
            var rate = line.ExchangeRate ?? input.ExchangeRate;
            Require(sourceCurrency != input.Currency || rate == 1, "Azonos tétel- és számlapénznemhez 1-es árfolyam szükséges.");
            return CalculateLine(line, input.Currency, rate, input.AdminVatPercent, sourceCurrency);
        }).ToArray();
        foreach (var cost in input.FixedAdminCosts) { Require(cost != null, "Hiányzó díjtétel."); ValidateObject(cost); Require(cost.NetAmount is >= -1000000000 and <= 1000000000, "Érvénytelen fix díj."); }
        var fixedNet = input.FixedAdminCosts.Sum(x => Round(x.NetAmount, input.Currency));
        var fixedVat = input.FixedAdminCosts.Sum(x => Round(Round(x.NetAmount, input.Currency) * input.AdminVatPercent / 100, input.Currency));
        return new(due, performance, lines.Sum(x => x.ConvertedNet), lines.Sum(x => x.AdminNet) + fixedNet, lines.Sum(x => x.Vat) + fixedVat, lines.Sum(x => x.Gross) + fixedNet + fixedVat, lines);
    }

    // Port of billing-form.component.ts calculatePerfmDate, not a new tax-law interpretation.
    public static DateOnly PeriodicPerformanceDate(DateOnly invoice, DateOnly due, DateOnly end)
        => invoice < end && due < end ? invoice : due > end ? (due <= end.AddDays(60) ? due : end.AddDays(60)) : end;

    public static LineAmounts CalculateLine(LineInput? line, string currency, decimal exchangeRate, decimal adminVatPercent = 27, string? sourceCurrency = null)
    {
        Require(line != null, "Üres számlatétel nem adható meg.");
        ValidateObject(line);
        Require(Enum.IsDefined(line.Kind), "Ismeretlen tételtípus.");
        Require(line.Quantity is > 0 and <= 1000000, "A mennyiség legyen pozitív, legfeljebb 1 000 000.");
        Require(line.UnitPrice is >= -1000000000 and <= 1000000000, "Az egységár legfeljebb ±1 000 000 000 lehet.");
        Require(exchangeRate is > 0 and <= 1000000, "Érvénytelen tételárfolyam.");
        Require(line.VatPercent is >= 0 and <= 100 && line.AdminPercent is >= 0 and <= 100, "A százalék 0–100 közé essen.");
        Require(line.Kind != LineKind.Damages || (line.VatPercent == 0 && line.AdminPercent == 0), "Kártérítéshez nulla áfa és adminisztrációs díj szükséges.");
        Require(line.Kind is not (LineKind.Advance or LineKind.Admin) || line.AdminPercent == 0, "Előlegre és adminisztrációs díjra nem számolható további adminisztrációs díj.");
        sourceCurrency ??= currency;
        Require(Currencies.Contains(sourceCurrency), "Ismeretlen tételpénznem.");
        var rawNet = line.Quantity * line.UnitPrice;
        var net = Round(rawNet, sourceCurrency);
        // The legacy screen converted the unrounded quantity × unit-price value.
        var converted = Round(rawNet * exchangeRate, currency);
        var admin = Round(converted * line.AdminPercent / 100, currency);
        var vat = Round(converted * line.VatPercent / 100, currency) + Round(admin * adminVatPercent / 100, currency);
        return new(net, converted, admin, vat, converted + admin + vat);
    }

    // Legacy server uses Math.Round's default banker's rounding; avoid binary floating point.
    public static decimal Round(decimal value, string currency) => decimal.Round(value, currency == "HUF" ? 0 : 2, MidpointRounding.ToEven);
    public static string[] Recipients(string value) => value.Split([';', ','], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    public static bool ValidRecipients(string value) => !value.Any(char.IsControl) && Recipients(value) is { Length: > 0 and <= 20 } addresses && addresses.All(x => new EmailAddressAttribute().IsValid(x));
    public static void ValidateObject(object value)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(value, new ValidationContext(value), errors, true))
            throw new BusinessException(string.Join(" ", errors.Select(x => x.ErrorMessage)));
    }
    public static void Require([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool condition, string message, int statusCode = 400)
    {
        if (!condition) throw new BusinessException(message, statusCode);
    }
}

public static class MergeGroupPolicy
{
    public static void Validate(IReadOnlyList<LineInput> lines)
    {
        // Zero is retained for records created by the refactor before BR-03. Once a group is used,
        // the old client required 1..100, nondecreasing order and increments of at most one.
        if (lines.All(x => x == null || x.MergeGroup == 0)) return;
        var previous = 0;
        foreach (var line in lines)
        {
            if (line == null) continue; // Calculate reports the existing business validation message.
            InvoicePolicy.Require(line.MergeGroup is >= 1 and <= 100, "A Merge értéke 1 és 100 közé essen.");
            InvoicePolicy.Require(line.MergeGroup >= previous && line.MergeGroup <= previous + 1,
                "A Merge csoportok sorrendben, kihagyás nélkül következzenek.");
            previous = line.MergeGroup;
        }
    }
}
