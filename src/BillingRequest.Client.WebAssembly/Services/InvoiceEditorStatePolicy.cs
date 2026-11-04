using BillingRequest.Contracts;

namespace BillingRequest.Client.Services;

public static class InvoiceEditorStatePolicy
{
    public static bool FieldsEditable(UserRole role, InvoiceDto? invoice)
        => UiAuthorization.CanCreate(role) && (invoice is null || invoice.Status is RequestStatus.Created or RequestStatus.Reverted);

    public static bool CanToggleNotInvoiced(UserRole role, InvoiceDto? invoice)
        => UiAuthorization.CanCreate(role) && invoice?.RuleId != null && invoice.Status is RequestStatus.Created or RequestStatus.NotInvoiced;
}
