using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace BillingRequest.Tests;

public sealed class RuleJobLifecycleTests
{
    [Fact]
    public async Task Generation_uses_rule_jobs_separately_from_blueprint_and_keeps_all_lines_of_active_job()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var blueprint = DomainTests.Input("Rule job blueprint");
        blueprint.Lines =
        [
            new() { JobNumber="JOB-A",ResourceCode=1,Description="A1",Quantity=1,UnitPrice=100 },
            new() { JobNumber="JOB-A",ResourceCode=2,Description="A2",Quantity=1,UnitPrice=200 },
            new() { JobNumber="JOB-B",ResourceCode=3,Description="B",Quantity=1,UnitPrice=300 }
        ];
        var input = new RuleInput { Name="Separate jobs",Invoice=blueprint,StartDate=new(2026,10,1),InvoiceDay=1,CreateDaysBefore=0,FixedInvoice=false,
            Jobs=[new(){JobNumber="JOB-A",ValidFrom=new(2026,10,1)}] };
        var created=(await (await client.PostAsJsonAsync("/api/rules",new SaveRule(input,0))).Content.ReadFromJsonAsync<RuleDto>())!;

        var first=(await (await client.PostAsJsonAsync("/api/rules/generate",new GenerateRequest(new(2026,10,1)))).Content.ReadFromJsonAsync<GenerationResult>())!;
        var firstInvoice=(await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{Assert.Single(first.InvoiceIds)}"))!;
        Assert.Equal(2,firstInvoice.Input.Lines.Count); Assert.All(firstInvoice.Input.Lines,x=>Assert.Equal("JOB-A",x.JobNumber));
        Assert.Equal("Separate jobs_Monthly_Current_2026-10-01",firstInvoice.Input.Name);

        created.Input.Jobs.Single().Obsolete=true; created.Input.Jobs.Single().ValidTo=new(2026,10,2);
        created.Input.Jobs.Add(new(){JobNumber="JOB-B",ValidFrom=new(2026,10,2)});
        var changed=(await (await client.PutAsJsonAsync($"/api/rules/{created.Id}",new SaveRule(created.Input,created.Version))).Content.ReadFromJsonAsync<RuleDto>())!;
        var second=(await (await client.PostAsJsonAsync("/api/rules/generate",new GenerateRequest(new(2026,11,1)))).Content.ReadFromJsonAsync<GenerationResult>())!;
        var secondInvoice=(await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{Assert.Single(second.InvoiceIds)}"))!;
        Assert.Single(secondInvoice.Input.Lines); Assert.Equal("JOB-B",secondInvoice.Input.Lines[0].JobNumber);
        Assert.Contains(changed.Input.Jobs,x=>x.JobNumber=="JOB-A"&&x.Obsolete);
    }

    [Fact]
    public async Task Rule_type_is_derived_from_active_job_master_data()
    {
        using var factory=new ApiFactory(); using var client=factory.CreateClient();
        using(var scope=factory.Services.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            db.MasterData.Add(new MasterDataEntry{Data=new(){Kind=MasterDataKind.Job,Company="HU_PS",Code="NCH-JOB",Name="NCH",JobCategory="Non Chargeable",Active=true}});
            await db.SaveChangesAsync();
        }
        var blueprint=DomainTests.Input("NCH rule"); blueprint.Lines[0].JobNumber="NCH-JOB";
        var input=new RuleInput{Name="NCH rule",Invoice=blueprint,StartDate=new(2026,10,1),InvoiceDay=1,Jobs=[new(){JobNumber="NCH-JOB"}]};
        var saved=(await (await client.PostAsJsonAsync("/api/rules",new SaveRule(input,0))).Content.ReadFromJsonAsync<RuleDto>())!;
        Assert.Equal("NCH",saved.Input.Invoice!.InvoiceType);
    }
}
