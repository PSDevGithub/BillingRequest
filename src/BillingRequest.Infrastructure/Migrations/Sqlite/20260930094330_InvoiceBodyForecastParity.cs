using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace BillingRequest.Infrastructure.Migrations.Sqlite;

[DbContext(typeof(SqliteBillingDbContext))]
[Migration("20260930094330_InvoiceBodyForecastParity")]
public sealed class InvoiceBodyForecastParity : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "Data_JobCategory", table: "MasterData", type: "TEXT", maxLength: 50, nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<bool>(name: "ForecastAccepted", table: "InvoiceDetails", type: "INTEGER", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<bool>(name: "ForecastAccepted", table: "RuleInvoiceDetails", type: "INTEGER", nullable: false, defaultValue: false);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Data_JobCategory", table: "MasterData");
        migrationBuilder.DropColumn(name: "ForecastAccepted", table: "InvoiceDetails");
        migrationBuilder.DropColumn(name: "ForecastAccepted", table: "RuleInvoiceDetails");
    }
}
