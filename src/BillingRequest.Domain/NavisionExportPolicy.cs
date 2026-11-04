using System.Globalization;
using BillingRequest.Contracts;
namespace BillingRequest.Domain;

public static partial class NavisionExportPolicy
{
    public static IReadOnlyList<IReadOnlyList<string>> Rows(Invoice invoice, decimal hufRate)
    {
        var result = new List<IReadOnlyList<string>>(); var input = invoice.Data;
        for (var index = 0; index < input.Lines.Count; index++)
        {
            var line = input.Lines[index]; var value = invoice.Totals.Lines[index];
            Add(line, value.ConvertedNet);
        }
        var fees = input.Lines.Select((line, i) => new { line.JobNumber, line.BudgetCode, Amount = invoice.Totals.Lines[i].AdminNet })
            .Concat(input.FixedAdminCosts.Select(x => new { x.JobNumber, x.BudgetCode, Amount = InvoicePolicy.Round(x.NetAmount, input.Currency) }))
            .GroupBy(x => (x.JobNumber, x.BudgetCode));
        foreach (var fee in fees.Where(x => x.Sum(y => y.Amount) != 0))
            Add(new LineInput { Kind = LineKind.Admin, JobNumber = fee.Key.JobNumber, BudgetCode = fee.Key.BudgetCode, Description = input.LanguageCode == "" ? "Adminisztrációs díj" : "Administration cost", ResourceCode = 17, Quantity = 1, Unit = "O", VatCode = input.AdminVatCode }, fee.Sum(x => x.Amount));
        return result;

        void Add(LineInput line, decimal net)
        {
            InvoicePolicy.Require(line.MergeGroup == 0, "Összevont exporttétel még nem támogatott.", 422);
            var unitPrice = InvoicePolicy.Round(net / line.Quantity, input.Currency);
            InvoicePolicy.Require(InvoicePolicy.Round(unitPrice * line.Quantity, input.Currency) == net, "Az export egységárának kerekítése eltérő nettót eredményezne. A tétel nem exportálható veszteség nélkül.", 422);
            var row = Columns.ToDictionary(x => x, _ => "");
            row["Document_Type"] = invoice.FormType == InvoiceFormType.Storno ? "3" : "2"; row["No_Series"] = "V-SZLA+"; row["Document_No"] = invoice.Id.ToString(CultureInfo.InvariantCulture);
            row["OriginalDocumentNo"] = invoice.FormType == InvoiceFormType.Storno || invoice.FormType == InvoiceFormType.New && invoice.InvoiceReceivedByCustomer == true
                ? invoice.OriginalInvoiceNumber : "";
            row["External_Document_No"] = invoice.ExternalId; row["Sell_to_CustomerNo"] = row["Bill_to_CustomerNo"] = input.CustomerCode;
            row["Language_Code"] = input.LanguageCode;
            row["Bank_No"] = input.Company == "HU_AAPS" ? input.Currency == "EUR" ? "B-ERS-EUR" : "B-COM-HUF" : input.Currency == "HUF" ? "B-COM-HUF" : "B-COM-EUR";
            row["HeaderText"] = input.HeaderText; row["Posting_Description"] = input.ServiceDescription;
            row["PeriodicalSettlement"] = input.PeriodicSettlement && invoice.FormType != InvoiceFormType.Storno ? "yes" : "";
            row["ServicePeriod_Start"] = (input.PeriodStart ?? input.InvoiceDate).ToString("yyyy/MM/dd"); row["ServicePeriod_End"] = (input.PeriodEnd ?? input.InvoiceDate).ToString("yyyy/MM/dd");
            row["PostingDate"] = input.InvoiceDate.ToString("yyyy/MM/dd"); row["VATDate"] = invoice.Totals.PerformanceDate.ToString("yyyy/MM/dd"); row["DueDate"] = invoice.Totals.DueDate.ToString("yyyy/MM/dd");
            row["CurrencyCode"] = input.Currency == "HUF" ? "" : input.Currency; row["CurrencyFactor"] = Number(decimal.Round(hufRate, 4, MidpointRounding.ToEven));
            row["DimensionCode1"] = row["DimensionCode1_line"] = line.JobNumber; row["DimensionCode2"] = row["DimensionCode2_line"] = input.CustomerDimension;
            row["DimensionCode4_line"] = line.BudgetCode;
            row["Option"] = line.Kind is LineKind.Advance or LineKind.Damages ? "1" : "3";
            var resource = line.Kind switch { LineKind.Damages => 86311, LineKind.Advance => 44111, LineKind.OutOfPocket => 29, LineKind.Admin => 17, _ => line.ResourceCode };
            row["Resource_Code"] = row["DimensionCode5_line"] = resource.ToString("D2");
            row["Quantity"] = Number(line.Quantity); row["Unit_of_Measure_Code"] = line.Unit.ToUpperInvariant();
            row["Unit_Price"] = Number(unitPrice);
            row["VAT_Prod__Posting_Group"] = line.Kind == LineKind.Damages ? "AKK" : line.VatCode;
            row["Gen__Prod__Posting_Group"] = line.Kind is LineKind.Damages or LineKind.Advance ? "SZOLG" : "";
            var chunks = SplitDescription(line.Description);
            row["Description"] = chunks[0]; result.Add(Columns.Select(x => row[x]).ToArray());
            foreach (var chunk in chunks.Skip(1))
            {
                var continuation = new Dictionary<string, string>(row);
                foreach (var key in Columns.Skip(Array.IndexOf(Columns, "Option"))) continuation[key] = "";
                continuation["Description"] = chunk; result.Add(Columns.Select(x => continuation[x]).ToArray());
            }
        }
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
