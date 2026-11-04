using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class InvoiceEditorParity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AdminMergeGroup",
                table: "RuleInvoiceDetails",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "AdminMergeGroup",
                table: "InvoiceDetails",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdminMergeGroup",
                table: "RuleInvoiceDetails");

            migrationBuilder.DropColumn(
                name: "AdminMergeGroup",
                table: "InvoiceDetails");
        }
    }
}

