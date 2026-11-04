using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace BillingRequest.Infrastructure.Migrations.SqlServer;

[DbContext(typeof(SqlServerBillingDbContext))]
[Migration("20260930094336_InvoiceBodyForecastParity")]
public sealed class InvoiceBodyForecastParity : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "Data_JobCategory", table: "MasterData", type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<bool>(name: "ForecastAccepted", table: "InvoiceDetails", type: "bit", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<bool>(name: "ForecastAccepted", table: "RuleInvoiceDetails", type: "bit", nullable: false, defaultValue: false);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Data_JobCategory", table: "MasterData");
        migrationBuilder.DropColumn(name: "ForecastAccepted", table: "InvoiceDetails");
        migrationBuilder.DropColumn(name: "ForecastAccepted", table: "RuleInvoiceDetails");
    }
}
