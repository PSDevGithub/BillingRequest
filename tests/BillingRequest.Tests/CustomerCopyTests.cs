using System.Net;
using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;

namespace BillingRequest.Tests;

public sealed class CustomerCopyTests
{
    [Fact]
    public async Task CopyRefreshesMatchingCompanyCustomerAndPreservesOriginalAndDeliveryOverrides()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var input = DomainTests.Input("Original customer data");
        input.RecipientName="Delivery name"; input.PostalAddress="Delivery address"; input.PaymentDays=30;
        var original=(await (await client.PostAsJsonAsync("/api/invoices",input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        async Task Master(MasterDataInput data) => (await client.PostAsJsonAsync("/api/master-data",new SaveMasterData(data,0))).EnsureSuccessStatusCode();
        await Master(new(){Kind=MasterDataKind.Customer,Company="HU_AAPS",Code=input.CustomerCode,Name="Wrong company"});
        await Master(new(){Kind=MasterDataKind.Customer,Company=input.Company,Code=input.CustomerCode,Name="Current customer",Address="New address",PostCode="1234",VatNumber="NEW-VAT",EuVatNumber="",LanguageCode="EN",VatPostingGroup="NEW",PaymentTerm="NET45"});
        await Master(new(){Kind=MasterDataKind.PaymentTerm,Company=input.Company,Code="NET45",Name="45 days",NumericValue=45});
        input.Name="Customer-refreshed copy";input.Lines[0].Quantity=7;input.EuVatNumber="OLD-EU";
        var response=await client.PostAsJsonAsync($"/api/invoices/{original.Id}/copy",new CopyInvoiceRequest(input));response.EnsureSuccessStatusCode();
        var copy=(await response.Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.Equal("Current customer",copy.Input.CustomerName);Assert.Equal("New address",copy.Input.RegisteredAddress);
        Assert.Equal("1234",copy.Input.RegisteredPostCode);Assert.Equal("NEW-VAT",copy.Input.VatNumber);Assert.Empty(copy.Input.EuVatNumber);
        Assert.Equal("EN",copy.Input.LanguageCode);Assert.Equal("NEW",copy.Input.VatPostingGroup);Assert.Equal("NET45",copy.Input.PaymentTermCode);Assert.Equal(45,copy.Input.PaymentDays);
        Assert.Equal(copy.Input.InvoiceDate.AddDays(45),copy.Totals.DueDate);
        Assert.Equal("Delivery name",copy.Input.RecipientName);Assert.Equal("Delivery address",copy.Input.PostalAddress);Assert.Equal(7,copy.Input.Lines[0].Quantity);
        var saved=(await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{original.Id}"))!;
        Assert.Equal(original.Input.CustomerName,saved.Input.CustomerName);Assert.Equal(30,saved.Input.PaymentDays);Assert.Equal(original.Version,saved.Version);
    }

    [Fact]
    public async Task UnknownPaymentTermRejectsCopyWithoutPersistingAnotherInvoice()
    {
        using var factory=new ApiFactory();using var client=factory.CreateClient();var input=DomainTests.Input("Payment original");
        var original=(await (await client.PostAsJsonAsync("/api/invoices",input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        (await client.PostAsJsonAsync("/api/master-data",new SaveMasterData(new(){Kind=MasterDataKind.Customer,Code=input.CustomerCode,Name="Customer",PaymentTerm="UNMAPPED"},0))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.UnprocessableEntity,(await client.PostAsJsonAsync($"/api/invoices/{original.Id}/copy",new CopyInvoiceRequest())).StatusCode);
        Assert.Single((await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices"))!.Items);
    }

    [Theory]
    [InlineData("45DAY",45)] [InlineData("0DAY",0)] [InlineData("365DAY",365)] [InlineData("14",14)]
    public void LegacyDayCodesAreSupported(string code,int days)
    {
        var input=DomainTests.Input();input.FixedDueDate=new(2027,1,1);
        CustomerCopyPolicy.Refresh(input,new(){PaymentTerm=code},null);
        Assert.Equal(code,input.PaymentTermCode);Assert.Equal(days,input.PaymentDays);Assert.Equal(new DateOnly(2027,1,1),input.FixedDueDate);
    }
}
