using System.Globalization;
using BillingRequest.Contracts;
using BillingRequest.Domain;

namespace BillingRequest.Application;

public static class BillingReportWriter
{
    private static string Number(decimal value) => value.ToString(CultureInfo.InvariantCulture);
    private static string Date(DateOnly? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
    private static string Period(InvoiceInput input) => input.PeriodStart is { } start && input.PeriodEnd is { } end
        ? start.Year == end.Year && start.Month == end.Month ? end.ToString("yyyy-MM") : $"{start:yyyy-MM} - {end:yyyy-MM}" : "";

    public static byte[] Write(IReadOnlyList<Invoice> invoices)
    {
        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "ID", "Form_Name", "InvoiceSource", "Customer_ID", "Customer_Name", "Periodic_settlement", "Invoice_Date", "ServicePeriod_StartDate", "ServicePeriod_EndDate", "PERIOD", "Due_Date", "VAT_Date", "Payment_Term", "H_Inv_Currency", "Agreement_Currency", "H_Currency_Rate", "SendByPost", "DateOfCompletition", "NAVISION_Document_No_", "VAT_Posting_Group", "LineType", "Job_No_", "Resource_Code", "Description", "Measure", "Inv_Currency", "Currency_Rate", "vatCode", "Quantity", "UnitPrice", "NetAmount", "ConvertedNetAmount" }
        };
        foreach (var invoice in invoices)
        {
            var input = invoice.Data;
            for (var index = 0; index < input.Lines.Count; index++)
            {
                var line = input.Lines[index];
                var amounts = invoice.Totals.Lines[index];
                rows.Add([Number(invoice.Id), input.Name, input.Company, input.CustomerCode, input.CustomerName,
                    input.PeriodicSettlement.ToString(), Date(input.InvoiceDate), Date(input.PeriodStart), Date(input.PeriodEnd), Period(input),
                    Date(invoice.Totals.DueDate), Date(invoice.Totals.PerformanceDate), Number(input.PaymentDays), input.Currency, input.AgreementCurrency,
                    Number(input.ExchangeRate), input.SendByPost.ToString(), Date(BillingReportPolicy.CompletionDate(invoice)), invoice.DocumentNumber,
                    input.VatPostingGroup, LineType(line.Kind), line.JobNumber, Number(line.ResourceCode), line.Description, line.Unit,
                    string.IsNullOrEmpty(line.Currency) ? input.AgreementCurrency : line.Currency, Number(line.ExchangeRate ?? input.ExchangeRate),
                    line.VatCode, Number(line.Quantity), Number(line.UnitPrice), Number(amounts.Net), Number(amounts.ConvertedNet)]);
            }
            var adminFees = input.Lines.Select((line, index) => new { line.JobNumber, line.BudgetCode, Amount = invoice.Totals.Lines[index].AdminNet })
                .Concat(input.FixedAdminCosts.Select(cost => new { cost.JobNumber, cost.BudgetCode, Amount = InvoicePolicy.Round(cost.NetAmount, input.Currency) }))
                .GroupBy(item => (item.JobNumber, item.BudgetCode))
                .Select(group => new { group.Key.JobNumber, Amount = group.Sum(item => item.Amount) })
                .Where(group => group.Amount != 0);
            foreach (var fee in adminFees)
            {
                rows.Add([Number(invoice.Id), input.Name, input.Company, input.CustomerCode, input.CustomerName,
                    input.PeriodicSettlement.ToString(), Date(input.InvoiceDate), Date(input.PeriodStart), Date(input.PeriodEnd), Period(input),
                    Date(invoice.Totals.DueDate), Date(invoice.Totals.PerformanceDate), Number(input.PaymentDays), input.Currency, input.AgreementCurrency,
                    Number(input.ExchangeRate), input.SendByPost.ToString(), Date(BillingReportPolicy.CompletionDate(invoice)), invoice.DocumentNumber,
                    input.VatPostingGroup, "admincost", fee.JobNumber, "17", input.LanguageCode == "" ? "Adminisztrációs díj" : "Administration cost", "O",
                    input.Currency, "1", input.AdminVatCode, "1", Number(fee.Amount), Number(fee.Amount), Number(fee.Amount)]);
            }
        }
        return PivotSpreadsheetWriter.Write(rows);
    }

    private static string LineType(LineKind kind) => kind switch
    {
        LineKind.Normal => "normal", LineKind.OutOfPocket => "out of pocket", LineKind.OtherFee => "other fee",
        LineKind.Damages => "damages", LineKind.Advance => "advance payment", LineKind.Admin => "admin cost", _ => kind.ToString()
    };
}
