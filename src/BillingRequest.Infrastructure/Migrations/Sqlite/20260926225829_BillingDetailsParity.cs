using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class BillingDetailsParity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PaymentTermCode",
                table: "RuleInvoiceDetails",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PaymentTermCode",
                table: "InvoiceDetails",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PaymentTermCode",
                table: "RuleInvoiceDetails");

            migrationBuilder.DropColumn(
                name: "PaymentTermCode",
                table: "InvoiceDetails");
        }
    }
}
