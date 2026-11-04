using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.FreshMigrations.Sqlite
{
    /// <inheritdoc />
    public partial class CentralEmailDelivery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SendEmailCentrally",
                table: "RuleInvoiceDetails",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SendEmailCentrally",
                table: "InvoiceDetails",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SendEmailCentrally",
                table: "RuleInvoiceDetails");

            migrationBuilder.DropColumn(
                name: "SendEmailCentrally",
                table: "InvoiceDetails");
        }
    }
}
