using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class InvoiceWorkflowCompletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Invoices_Company_Name",
                table: "Invoices");

            migrationBuilder.AddColumn<string>(
                name: "CustomerCode",
                table: "Invoices",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "",
                collation: "Latin1_General_100_CI_AS");

            migrationBuilder.AddColumn<DateOnly>(
                name: "PerformanceDate",
                table: "Invoices",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.CreateTable(
                name: "AttachmentDrafts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Owner = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    Length = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttachmentDrafts", x => x.Id);
                });

            migrationBuilder.Sql("""
                UPDATE invoice
                SET invoice.CustomerCode = COALESCE(details.CustomerCode, ''),
                    invoice.PerformanceDate = COALESCE(details.PerformanceDate, invoice.InvoiceDate)
                FROM Invoices invoice
                LEFT JOIN InvoiceDetails details ON details.InvoiceId = invoice.Id;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_Company_CustomerCode_Name",
                table: "Invoices",
                columns: new[] { "Company", "CustomerCode", "Name" },
                unique: true,
                filter: "[Archived] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentDrafts_ExpiresAt",
                table: "AttachmentDrafts",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentDrafts_Owner_SetId",
                table: "AttachmentDrafts",
                columns: new[] { "Owner", "SetId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttachmentDrafts");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_Company_CustomerCode_Name",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "CustomerCode",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "PerformanceDate",
                table: "Invoices");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_Company_Name",
                table: "Invoices",
                columns: new[] { "Company", "Name" },
                unique: true,
                filter: "[Archived] = 0");
        }
    }
}
