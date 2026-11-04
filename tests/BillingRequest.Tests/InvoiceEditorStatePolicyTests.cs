extern alias ClientApp;

using BillingRequest.Contracts;
using BillingRequest.Domain;
using InvoiceEditorStatePolicy = ClientApp::BillingRequest.Client.Services.InvoiceEditorStatePolicy;

namespace BillingRequest.Tests;

public sealed class InvoiceEditorStatePolicyTests
{
    [Fact]
    public void GeneratedCreatedFormAllowsEditingAndNotInvoicedToggle()
    {
        var invoice = Invoice(RequestStatus.Created, 12345);

        Assert.True(InvoiceEditorStatePolicy.FieldsEditable(UserRole.Administrator, invoice));
        Assert.True(InvoiceEditorStatePolicy.CanToggleNotInvoiced(UserRole.Administrator, invoice));
    }

    [Fact]
    public void NotInvoicedFormOnlyAllowsStatusToggle()
    {
        var invoice = Invoice(RequestStatus.NotInvoiced, 12345);

        Assert.False(InvoiceEditorStatePolicy.FieldsEditable(UserRole.Administrator, invoice));
        Assert.True(InvoiceEditorStatePolicy.CanToggleNotInvoiced(UserRole.Administrator, invoice));
    }

    [Fact]
    public void ManualOrReadOnlyFormsDoNotExposeNotInvoicedToggle()
    {
        Assert.False(InvoiceEditorStatePolicy.CanToggleNotInvoiced(UserRole.Administrator, Invoice(RequestStatus.Created)));
        Assert.False(InvoiceEditorStatePolicy.CanToggleNotInvoiced(UserRole.Dispatch, Invoice(RequestStatus.NotInvoiced, 12345)));
        Assert.False(InvoiceEditorStatePolicy.FieldsEditable(UserRole.Administrator, Invoice(RequestStatus.Approved, 12345)));
    }

    private static InvoiceDto Invoice(RequestStatus status, int? ruleId = null)
    {
        var input = DomainTests.Input();
        var totals = InvoicePolicy.Calculate(input);
        return new(12345, 1, status, input, totals, false, false, ruleId, []);
    }
}
