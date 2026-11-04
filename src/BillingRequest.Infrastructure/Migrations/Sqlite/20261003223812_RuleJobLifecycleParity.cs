using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class RuleJobLifecycleParity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RuleJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    RuleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    JobNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    LegacyJobId = table.Column<int>(type: "INTEGER", nullable: true),
                    Obsolete = table.Column<bool>(type: "INTEGER", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleJobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RuleJobs_Rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RuleJobHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    RuleJobId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RuleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    JobNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Obsolete = table.Column<bool>(type: "INTEGER", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Actor = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    At = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleJobHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RuleJobHistory_RuleJobs_RuleJobId",
                        column: x => x.RuleJobId,
                        principalTable: "RuleJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RuleJobHistory_RuleId_At",
                table: "RuleJobHistory",
                columns: new[] { "RuleId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_RuleJobHistory_RuleJobId",
                table: "RuleJobHistory",
                column: "RuleJobId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleJobs_RuleId_JobNumber",
                table: "RuleJobs",
                columns: new[] { "RuleId", "JobNumber" },
                unique: true);

            migrationBuilder.Sql(@"
INSERT INTO ""RuleJobs"" (""Id"",""RuleId"",""JobNumber"",""LegacyJobId"",""Obsolete"",""ValidFrom"",""ValidTo"",""CreatedBy"",""ModifiedBy"",""CreatedAt"",""ModifiedAt"")
SELECT upper(hex(randomblob(4))||'-'||hex(randomblob(2))||'-'||hex(randomblob(2))||'-'||hex(randomblob(2))||'-'||hex(randomblob(6))),s.RuleId,s.JobNumber,NULL,0,r.""Data_StartDate"",NULL,'migration','migration',strftime('%Y-%m-%dT%H:%M:%fZ','now'),strftime('%Y-%m-%dT%H:%M:%fZ','now')
FROM (
    SELECT ""InvoiceInputRuleInputBillingRuleId"" RuleId,""JobNumber"" FROM ""RuleInvoiceLines"" WHERE ""JobNumber""<>''
    UNION
    SELECT ""InvoiceInputRuleInputBillingRuleId"",""JobNumber"" FROM ""RuleFixedAdminCosts"" WHERE ""JobNumber""<>''
) s JOIN ""Rules"" r ON r.""Id""=s.RuleId;

INSERT INTO ""RuleJobHistory"" (""Id"",""RuleJobId"",""RuleId"",""JobNumber"",""Obsolete"",""ValidFrom"",""ValidTo"",""Actor"",""At"")
SELECT upper(hex(randomblob(4))||'-'||hex(randomblob(2))||'-'||hex(randomblob(2))||'-'||hex(randomblob(2))||'-'||hex(randomblob(6))),j.""Id"",j.""RuleId"",j.""JobNumber"",j.""Obsolete"",j.""ValidFrom"",j.""ValidTo"",'migration',j.""CreatedAt"" FROM ""RuleJobs"" j;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RuleJobHistory");

            migrationBuilder.DropTable(
                name: "RuleJobs");
        }
    }
}
