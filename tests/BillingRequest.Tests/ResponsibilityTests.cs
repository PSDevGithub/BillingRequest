using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;

namespace BillingRequest.Tests;

public sealed class ResponsibilityTests
{
    [Theory]
    [InlineData("manager")]
    [InlineData("REGIONAL")]
    [InlineData("senior")]
    [InlineData("invoice")]
    public void ActionResponsibilityMatchesEveryLegacyJobRole(string subject)
    {
        var job = new MasterDataInput
        {
            ManagerId = "manager",
            RegionalManagerId = "regional",
            SeniorId = "senior",
            InvoiceResponsibleId = "invoice"
        };

        Assert.True(ResponsibilityPolicy.IsResponsible(job, subject));
        Assert.False(ResponsibilityPolicy.IsResponsible(job, "other"));
        Assert.False(ResponsibilityPolicy.IsResponsible(null, subject));
    }

    [Fact]
    public async Task ActionReadinessReportsResponsibilityAndMissingJobs()
    {
        using var factory = new ApiFactory(UserRole.Administrator, "responsible-user");
        using var client = factory.CreateClient();
        var input = DomainTests.Input("Action readiness");
        input.Lines[0].JobNumber = "READY-JOB";
        input.FixedAdminCosts.Add(new() { JobNumber = "MISSING-JOB", NetAmount = 100 });
        var job = new MasterDataInput
        {
            Kind = MasterDataKind.Job,
            Company = input.Company,
            Code = "READY-JOB",
            Name = "Ready job",
            InvoiceResponsibleId = "responsible-user",
            InvoiceResponsibleName = "Responsible user",
            Active = true
        };
        (await client.PostAsJsonAsync("/api/master-data", new SaveMasterData(job, 0))).EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync("/api/invoices/action-readiness", input);

        response.EnsureSuccessStatusCode();
        var readiness = (await response.Content.ReadFromJsonAsync<InvoiceActionReadiness>())!;
        Assert.True(readiness.IsResponsible);
        Assert.Equal(["MISSING-JOB"], readiness.MissingJobNumbers);
    }

    [Theory]
    [InlineData(0,"Manager","senior",true)]
    [InlineData(4,"Assistant","senior",true)]
    [InlineData(0,"Partner","manager",true)]
    [InlineData(5,"Manager","manager",false)]
    public void LegacyStaffClassificationAndOtherPreserveOriginalBranches(int type,string staffRole,string expected,bool other)
    {
        var job=new MasterDataInput { ManagerId="manager",ManagerName="Manager",SeniorId="senior",SeniorName="Senior" };
        Assert.Equal(expected,Assert.Single(ResponsibilityPolicy.People(job,UserRole.Administrator,type,staffRole)).Id);
        Assert.Equal(other,ResponsibilityPolicy.MatchesOther(job,UserRole.Administrator,type));
        Assert.True(ResponsibilityPolicy.MatchesOther(new(),UserRole.Administrator,type));
    }
    [Theory]
    [InlineData(UserRole.Manager, "senior")]
    [InlineData(UserRole.Assistant, "senior")]
    [InlineData(UserRole.Finance, "manager")]
    [InlineData(UserRole.Administrator, "manager")]
    public void SelectsJobStaffForRoleAndDeduplicatesIdentity(UserRole role, string expected)
    {
        var job = new MasterDataInput { ManagerId="manager", ManagerName="Manager", RegionalManagerId="manager", RegionalManagerName="Manager", SeniorId="senior", SeniorName="Senior", InvoiceResponsibleId="senior", InvoiceResponsibleName="Senior" };
        Assert.Equal(expected, Assert.Single(ResponsibilityPolicy.People(job,role)).Id);
        Assert.Empty(ResponsibilityPolicy.People(null,role));
        Assert.Empty(ResponsibilityPolicy.People(new(),role));
    }

    [Fact]
    public async Task ListUsesCurrentJobStaffAndCompanyInsteadOfCreator()
    {
        using var factory=new ApiFactory(); using var client=factory.CreateClient();
        async Task<MasterDataDto> Job(string company,string code,string id,string name)
        {
            var response=await client.PostAsJsonAsync("/api/master-data",new SaveMasterData(new(){Kind=MasterDataKind.Job,Company=company,Code=code,Name=code,ManagerId=id,ManagerName=name,Active=false},0));
            response.EnsureSuccessStatusCode();return (await response.Content.ReadFromJsonAsync<MasterDataDto>())!;
        }
        var input=DomainTests.Input("Staff matching");
        var job=await Job(input.Company,input.Lines[0].JobNumber,"staff-1","Same name");
        await Job("HU_AAPS",input.Lines[0].JobNumber,"foreign","Wrong company");
        await Job(input.Company,"ADMIN-JOB","staff-2","Same name");
        input.FixedAdminCosts.Add(new(){JobNumber="ADMIN-JOB",NetAmount=100});
        (await client.PostAsJsonAsync("/api/invoices",input)).EnsureSuccessStatusCode();
        var row=Assert.Single((await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices"))!.Items);
        Assert.Equal(new[]{"staff-1","staff-2"},row.Responsibles!.Select(x=>x.Id).Order().ToArray());
        Assert.DoesNotContain(row.Responsibles!,x=>x.Id==row.CreatedBy || x.Id=="foreign");
        job.Input.ManagerName="Changed manager name";
        (await client.PutAsJsonAsync($"/api/master-data/{job.Id}",new SaveMasterData(job.Input,job.Version))).EnsureSuccessStatusCode();
        row=Assert.Single((await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices"))!.Items);
        Assert.Contains(row.Responsibles!,x=>x.Id=="staff-1"&&x.Name=="Changed manager name");
    }

    [Fact]
    public async Task ResponsibleFilterOptionsAndPagingAreEvaluatedOnTheServer()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        async Task AddJob(string code, string person, string name)
        {
            var response = await client.PostAsJsonAsync("/api/master-data", new SaveMasterData(new()
            { Kind=MasterDataKind.Job,Company="HU_PS",Code=code,Name=code,ManagerId=person,ManagerName=name },0));
            response.EnsureSuccessStatusCode();
        }
        await AddJob("FILTER-JOB-1","person-1","First responsible");
        await AddJob("FILTER-JOB-2","person-2","Second responsible");
        var first=DomainTests.Input("Responsible filter first");first.Lines[0].JobNumber="FILTER-JOB-1";
        var second=DomainTests.Input("Responsible filter second");second.Lines[0].JobNumber="FILTER-JOB-2";
        (await client.PostAsJsonAsync("/api/invoices",first)).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/invoices",second)).EnsureSuccessStatusCode();

        var options=await client.GetFromJsonAsync<ResponsibleFilterOptions>("/api/invoice-responsibles");
        Assert.Contains(options!.People,x=>x.Id=="person-1"&&x.Name=="First responsible");
        Assert.Contains(options.People,x=>x.Id=="person-2"&&x.Name=="Second responsible");
        var filtered=await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices?page=1&pageSize=1&responsibleFilter=true&responsible=person-1");
        Assert.Equal(1,filtered!.Total);Assert.Equal("Responsible filter first",Assert.Single(filtered.Items).Name);
        var empty=await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices?page=1&pageSize=50&responsibleFilter=true");
        Assert.Equal(0,empty!.Total);Assert.Empty(empty.Items);
    }
}
