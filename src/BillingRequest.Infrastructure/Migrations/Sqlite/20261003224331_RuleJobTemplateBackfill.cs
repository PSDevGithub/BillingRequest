using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class RuleJobTemplateBackfill : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
INSERT INTO ""RuleJobs"" (""Id"",""RuleId"",""JobNumber"",""LegacyJobId"",""Obsolete"",""ValidFrom"",""ValidTo"",""CreatedBy"",""ModifiedBy"",""CreatedAt"",""ModifiedAt"")
SELECT upper(hex(randomblob(4))||'-'||hex(randomblob(2))||'-'||hex(randomblob(2))||'-'||hex(randomblob(2))||'-'||hex(randomblob(6))),s.RuleId,s.JobNumber,NULL,0,r.""Data_StartDate"",NULL,'template-backfill','template-backfill',strftime('%Y-%m-%dT%H:%M:%fZ','now'),strftime('%Y-%m-%dT%H:%M:%fZ','now')
FROM (
    SELECT r.""Id"" RuleId,l.""JobNumber"" JobNumber
    FROM ""Rules"" r JOIN ""InvoiceLines"" l ON l.""InvoiceInputInvoiceId""=r.""TemplateInvoiceId"" WHERE l.""JobNumber""<>''
    UNION
    SELECT r.""Id"",c.""JobNumber""
    FROM ""Rules"" r JOIN ""FixedAdminCosts"" c ON c.""InvoiceInputInvoiceId""=r.""TemplateInvoiceId"" WHERE c.""JobNumber""<>''
) s JOIN ""Rules"" r ON r.""Id""=s.RuleId
WHERE NOT EXISTS (SELECT 1 FROM ""RuleJobs"" j WHERE j.""RuleId""=s.RuleId AND j.""JobNumber""=s.JobNumber);

INSERT INTO ""RuleJobHistory"" (""Id"",""RuleJobId"",""RuleId"",""JobNumber"",""Obsolete"",""ValidFrom"",""ValidTo"",""Actor"",""At"")
SELECT upper(hex(randomblob(4))||'-'||hex(randomblob(2))||'-'||hex(randomblob(2))||'-'||hex(randomblob(2))||'-'||hex(randomblob(6))),j.""Id"",j.""RuleId"",j.""JobNumber"",j.""Obsolete"",j.""ValidFrom"",j.""ValidTo"",'template-backfill',j.""CreatedAt""
FROM ""RuleJobs"" j WHERE j.""CreatedBy""='template-backfill'
AND NOT EXISTS (SELECT 1 FROM ""RuleJobHistory"" h WHERE h.""RuleJobId""=j.""Id"");");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DELETE FROM ""RuleJobHistory"" WHERE ""RuleJobId"" IN (SELECT ""Id"" FROM ""RuleJobs"" WHERE ""CreatedBy""='template-backfill');
DELETE FROM ""RuleJobs"" WHERE ""CreatedBy""='template-backfill';");
        }
    }
}
