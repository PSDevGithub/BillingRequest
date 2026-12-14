using System.Globalization;
using BillingRequest.Contracts;
namespace BillingRequest.Domain;

public static partial class NavisionExportPolicy
{
    public static IReadOnlyList<IReadOnlyList<string>> Rows(Invoice invoice, decimal hufRate, string? customerDimension = null)
    {
        var result = new List<IReadOnlyList<string>>(); var input = invoice.Data;
        InvoicePolicy.Require(invoice.CalculationVersion != "Legacy-stored-v1",
            "A történeti számla exportjához az eredeti adminisztrációs díjak egyeztetése szükséges.", 422);
        for (var index = 0; index < input.Lines.Count; index++)
        {
            var line = input.Lines[index]; var value = invoice.Totals.Lines[index];
            Add(line, line.Kind == LineKind.Admin ? value.Net : value.ConvertedNet);
        }
        // The WCF export appended a job/budget group at its first nonzero contribution.
        // Once created, a group was still exported if subsequent credits cancelled it.
        var fees = input.Lines.Select((line, i) => new { line.JobNumber, line.BudgetCode, Amount = invoice.Totals.Lines[i].Net == 0 ? 0 : invoice.Totals.Lines[i].AdminNet })
            .Concat(input.FixedAdminCosts.Select(x => new { x.JobNumber, x.BudgetCode, Amount = InvoicePolicy.Round(x.NetAmount, input.Currency) }))
            .Where(x => x.Amount != 0)
            .GroupBy(x => (x.JobNumber, x.BudgetCode));
        foreach (var fee in fees)
            Add(new LineInput { Kind = LineKind.Admin, JobNumber = fee.Key.JobNumber, BudgetCode = fee.Key.BudgetCode, Description = input.LanguageCode == "" ? "Adminisztrációs díj" : "Administration cost", ResourceCode = 17, Quantity = 1, Unit = "O", VatCode = input.AdminVatCode }, fee.Sum(x => x.Amount));
        return result;

        void Add(LineInput line, decimal net)
        {
            // The legacy 62-column file retained individual lines and omitted Merge_Group_No.
            var unitPrice = line.Kind == LineKind.Admin ? net : InvoicePolicy.Round(net / (line.Quantity == 0 ? 1 : line.Quantity), input.Currency);
            var storno = invoice.FormType == InvoiceFormType.Storno;
            var row = Columns.ToDictionary(x => x, _ => "");
            row["Document_Type"] = storno ? "3" : "2"; row["No_Series"] = storno ? "V-JÓV+" : "V-SZLA+"; row["Document_No"] = invoice.Id.ToString(CultureInfo.InvariantCulture);
            row["OriginalDocumentNo"] = invoice.FormType == InvoiceFormType.Storno || invoice.FormType == InvoiceFormType.New && invoice.InvoiceReceivedByCustomer == true
                ? invoice.OriginalInvoiceNumber : "";
            row["External_Document_No"] = invoice.ExternalId; row["Sell_to_CustomerNo"] = row["Bill_to_CustomerNo"] = input.CustomerCode;
            var recipients = InvoicePolicy.Recipients(input.RecipientEmail).AsEnumerable();
            if (invoice.FormType is InvoiceFormType.Storno or InvoiceFormType.New)
                recipients = recipients.Append("PSFinance@ps-bpo.com");
            row["Email"] = string.Join(",", recipients);
            row["Language_Code"] = input.LanguageCode;
            row["Bank_No"] = input.Company == "HU_AAPS" ? input.Currency == "EUR" ? "B-ERS-EUR" : "B-COM-HUF" : input.Currency == "HUF" ? "B-COM-HUF" : "B-COM-EUR";
            row["HeaderText"] = input.HeaderText; row["Posting_Description"] = PostingDescription(input);
            row["PeriodicalSettlement"] = input.PeriodicSettlement ? "yes" : "";
            row["ServicePeriod_Start"] = (input.PeriodStart ?? input.InvoiceDate).ToString("yyyy/MM/dd"); row["ServicePeriod_End"] = (input.PeriodEnd ?? input.InvoiceDate).ToString("yyyy/MM/dd");
            row["PostingDate"] = input.InvoiceDate.ToString("yyyy/MM/dd"); row["VATDate"] = invoice.Totals.PerformanceDate.ToString("yyyy/MM/dd"); row["DueDate"] = invoice.Totals.DueDate.ToString("yyyy/MM/dd");
            row["CurrencyCode"] = input.Currency == "HUF" ? "" : input.Currency; row["CurrencyFactor"] = Number(decimal.Round(hufRate, 4, MidpointRounding.ToEven));
            row["DimensionCode1"] = row["DimensionCode1_line"] = line.JobNumber; row["DimensionCode2"] = row["DimensionCode2_line"] = customerDimension ?? input.CustomerDimension;
            row["DimensionCode4_line"] = line.BudgetCode;
            row["Option"] = line.Kind is LineKind.Advance or LineKind.Damages ? "1" : "3";
            var resource = line.ResourceCode > 0 ? line.ResourceCode : line.Kind switch { LineKind.Damages => 86311, LineKind.Advance => 44111, LineKind.OutOfPocket => 29, LineKind.Admin => 17, _ => line.ResourceCode };
            row["Resource_Code"] = row["DimensionCode5_line"] = resource.ToString("D2");
            row["Quantity"] = Number(line.Quantity); row["Unit_of_Measure_Code"] = line.Unit.ToUpperInvariant();
            row["Unit_Price"] = Number(storno ? -unitPrice : unitPrice);
            row["VAT_Prod__Posting_Group"] = line.VatCode;
            row["Gen__Prod__Posting_Group"] = line.Kind is LineKind.Damages or LineKind.Advance ? "SZOLG" : "";
            var chunks = SplitDescription(line.Description);
            row["Description"] = chunks[0]; result.Add(Columns.Select(x => row[x]).ToArray());
            foreach (var chunk in chunks.Skip(1))
            {
                var continuation = new Dictionary<string, string>(row);
                continuation["No_Series"] = "";
                continuation["Email"] = "";
                foreach (var key in Columns.Skip(Array.IndexOf(Columns, "Option"))) continuation[key] = "";
                continuation["Description"] = chunk; result.Add(Columns.Select(x => continuation[x]).ToArray());
            }
        }
    }
    private static string PostingDescription(InvoiceInput input)
    {
        if (!input.PeriodicSettlement || input.PeriodStart is not { } start || input.PeriodEnd is not { } end)
            return input.ServiceDescription;
        var hungarian = string.IsNullOrEmpty(input.LanguageCode);
        var culture = hungarian ? CultureInfo.GetCultureInfo("hu-HU") : CultureInfo.InvariantCulture;
        var format = hungarian ? "yyyy. MMMM" : "MMMM, yyyy";
        var first = start.ToString(format, culture);
        return start.Month == end.Month ? first : $"{first} - {end.ToString(format, culture)}";
    }
    private static string Number(decimal number) => number.ToString("0.########", CultureInfo.GetCultureInfo("hu-HU"));
    public static IReadOnlyList<string> SplitDescription(string description)
    {
        var text = string.Join(" ", description.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var result = new List<string>();
        while (text.Length > 50) { var length = text.LastIndexOf(' ', 49, 50); if (length <= 0) length = 50; result.Add(text[..length]); text = text[length..].TrimStart(); }
        if (text.Length > 0 || result.Count == 0) result.Add(text);
        return result;
    }
}
