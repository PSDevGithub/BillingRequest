using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class RuleJobTemplateBackfill : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
WITH JobSource AS (
    SELECT r.[Id] RuleId,l.[JobNumber]
    FROM [Rules] r JOIN [InvoiceLines] l ON l.[InvoiceInputInvoiceId]=r.[TemplateInvoiceId]
    WHERE l.[JobNumber]<>N''
    UNION
    SELECT r.[Id],c.[JobNumber]
    FROM [Rules] r JOIN [FixedAdminCosts] c ON c.[InvoiceInputInvoiceId]=r.[TemplateInvoiceId]
    WHERE c.[JobNumber]<>N''
)
INSERT INTO [RuleJobs] ([Id],[RuleId],[JobNumber],[LegacyJobId],[Obsolete],[ValidFrom],[ValidTo],[CreatedBy],[ModifiedBy],[CreatedAt],[ModifiedAt])
SELECT NEWID(),s.RuleId,s.JobNumber,NULL,0,r.[Data_StartDate],NULL,N'template-backfill',N'template-backfill',SYSDATETIMEOFFSET(),SYSDATETIMEOFFSET()
FROM JobSource s JOIN [Rules] r ON r.Id=s.RuleId
WHERE NOT EXISTS (SELECT 1 FROM [RuleJobs] j WHERE j.RuleId=s.RuleId AND j.JobNumber=s.JobNumber);

INSERT INTO [RuleJobHistory] ([Id],[RuleJobId],[RuleId],[JobNumber],[Obsolete],[ValidFrom],[ValidTo],[Actor],[At])
SELECT NEWID(),j.Id,j.RuleId,j.JobNumber,j.Obsolete,j.ValidFrom,j.ValidTo,N'template-backfill',j.CreatedAt
FROM [RuleJobs] j WHERE j.CreatedBy=N'template-backfill'
AND NOT EXISTS (SELECT 1 FROM [RuleJobHistory] h WHERE h.RuleJobId=j.Id);" );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DELETE h FROM [RuleJobHistory] h JOIN [RuleJobs] j ON j.Id=h.RuleJobId WHERE j.CreatedBy=N'template-backfill';
DELETE FROM [RuleJobs] WHERE [CreatedBy]=N'template-backfill';");
        }
    }
}
