using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class LegacyDataCompatibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Rules_Company_Name",
                table: "Rules");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_Company_CustomerCode_Name",
                table: "Invoices");

            migrationBuilder.CreateIndex(
                name: "IX_Rules_Company_Name",
                table: "Rules",
                columns: new[] { "Company", "Name" },
                filter: "\"Archived\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_Company_CustomerCode_Name",
                table: "Invoices",
                columns: new[] { "Company", "CustomerCode", "Name" },
                filter: "\"Archived\" = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Rules_Company_Name",
                table: "Rules");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_Company_CustomerCode_Name",
                table: "Invoices");

            migrationBuilder.CreateIndex(
                name: "IX_Rules_Company_Name",
                table: "Rules",
                columns: new[] { "Company", "Name" },
                unique: true,
                filter: "\"Archived\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_Company_CustomerCode_Name",
                table: "Invoices",
                columns: new[] { "Company", "CustomerCode", "Name" },
                unique: true,
                filter: "\"Archived\" = 0");
        }
    }
}
