using static BillingRequest.Domain.InvoicePolicy;
namespace BillingRequest.Domain;

public static class CurrencyPolicy
{
    // SAjax.CalculateCurrencyRate: last known rate at or before the requested date.
    public static decimal CrossRate(IEnumerable<ExchangeRate> rates, string from, string to, DateOnly asOf)
    {
        Require(!string.IsNullOrWhiteSpace(from) && !string.IsNullOrWhiteSpace(to), "Pénznem szükséges.");
        if (from == to) return 1;
        decimal Huf(string currency)
        {
            if (currency == "HUF") return 1;
            var rate = rates.Where(x => x.Currency == currency && x.Date <= asOf).OrderByDescending(x => x.Date).FirstOrDefault();
            Require(rate is { HufPerUnit: > 0 }, $"Nincs használható {currency} árfolyam erre a dátumra: {asOf}.", 422);
            return rate.HufPerUnit;
        }
        return decimal.Round(Huf(from) / Huf(to), 8, MidpointRounding.ToEven);
    }
}
