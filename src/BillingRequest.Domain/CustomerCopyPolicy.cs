using System.Globalization;
using BillingRequest.Contracts;
using static BillingRequest.Domain.InvoicePolicy;

namespace BillingRequest.Domain;

public static class CustomerCopyPolicy
{
    public static void Refresh(InvoiceInput invoice, MasterDataInput customer, MasterDataInput? paymentTerm)
    {
        invoice.CustomerName = customer.Name;
        invoice.RegisteredAddress = customer.Address;
        invoice.RegisteredPostCode = customer.PostCode;
        invoice.LanguageCode = customer.LanguageCode;
        invoice.VatPostingGroup = customer.VatPostingGroup;
        invoice.VatNumber = customer.VatNumber;
        invoice.EuVatNumber = customer.EuVatNumber;
        // Delivery overrides and the fixed due date belong to the copied form.
        if (string.IsNullOrWhiteSpace(customer.PaymentTerm)) return;
        var code = customer.PaymentTerm.Trim();
        invoice.PaymentTermCode = code;
        var number = code.EndsWith("DAY", StringComparison.OrdinalIgnoreCase) ? code[..^3] : code;
        decimal? days = paymentTerm?.NumericValue;
        if (!days.HasValue && int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)) days = parsed;
        Require(days.HasValue && days.Value is >= 0 and <= 365 && decimal.Truncate(days.Value) == days.Value,
            "Az ügyfél fizetési feltételéhez nem található érvényes napérték.", 422);
        invoice.PaymentDays = (int)days!.Value;
    }
}
