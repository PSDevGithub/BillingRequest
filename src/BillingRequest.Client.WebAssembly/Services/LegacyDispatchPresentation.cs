using BillingRequest.Contracts;

namespace BillingRequest.Client.Services;

public static class LegacyDispatchPresentation
{
    public static readonly string[] EmailColumns = ["ID", "Doc. No", "Form Name", "Customer Name", "Period", "Status"];
    public static readonly string[] EmailWidths = ["table__td--id", "table__td--doc-name", "table__td--form-name", "table__td--cust-name", "table__td--period", "table__td--status"];
    public static readonly string[] EmailPlaceholders = ["ID...", "Filter Doc.", "Filter Form Name...", "Filter Customer Name...", "Filter Period...", "Filter Email..."];
    public static readonly string[] PostColumns = ["ID", "Doc. No", "Recipient", "Recipient Person", "Address", "NOA", "Post State"];
    public static readonly string[] PostWidths = ["table__td--id", "table__td--doc-name", "table__td--rec-name", "table__td--recp-name", "table__td--address", "table__td--attach", "table__td--post"];
    public static readonly string[] PostPlaceholders = ["ID...", "Filter Doc...", "Filter Recipient...", "Filter Rec.Person...", "Filter Address...", "Filter NOA...", "Filter Post..."];

    public static DispatchState EmailState(InvoiceSummary invoice, IEnumerable<DispatchDto> dispatches)
        => dispatches.Where(x => x.InvoiceId == invoice.Id && x.Kind == DispatchKind.Invoice)
            .OrderByDescending(x => x.CreatedAt).Select(x => (DispatchState?)x.State).FirstOrDefault() ?? DispatchState.Pending;

    public static string Value(InvoiceSummary invoice, int column, bool email, IEnumerable<DispatchDto> dispatches)
        => email
            ? column switch { 0 => invoice.Number.ToString(), 1 => invoice.DocumentNumber, 2 => invoice.Name, 3 => invoice.CustomerName, 4 => invoice.Period, 5 => EmailState(invoice, dispatches).ToString(), _ => "" }
            : column switch { 0 => invoice.Number.ToString(), 1 => invoice.DocumentNumber, 2 => invoice.RecipientName, 3 => invoice.RecipientPerson, 4 => invoice.PostalAddress, 5 => invoice.AttachmentCount.ToString(), 6 => invoice.Posted ? "Posted" : "Pending", _ => "" };

    public static bool IsSelectable(InvoiceSummary invoice, bool email, IEnumerable<DispatchDto> dispatches)
        => email ? EmailState(invoice, dispatches) != DispatchState.Sent : !invoice.Posted;
}
