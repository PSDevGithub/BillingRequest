using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.Sqlite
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
                type: "TEXT",
                maxLength: 150,
                nullable: false,
                defaultValue: "",
                collation: "NOCASE");

            migrationBuilder.AddColumn<DateOnly>(
                name: "PerformanceDate",
                table: "Invoices",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.CreateTable(
                name: "AttachmentDrafts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SetId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Owner = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    FileName = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    ContentType = table.Column<string>(type: "TEXT", nullable: false),
                    Content = table.Column<byte[]>(type: "BLOB", nullable: false),
                    Length = table.Column<long>(type: "INTEGER", nullable: false),
                    Sha256 = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttachmentDrafts", x => x.Id);
                });

            migrationBuilder.Sql("""
                UPDATE "Invoices"
                SET "CustomerCode" = COALESCE((SELECT "CustomerCode" FROM "InvoiceDetails" WHERE "InvoiceDetails"."InvoiceId" = "Invoices"."Id"), ''),
                    "PerformanceDate" = COALESCE((SELECT "PerformanceDate" FROM "InvoiceDetails" WHERE "InvoiceDetails"."InvoiceId" = "Invoices"."Id"), "InvoiceDate");
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_Company_CustomerCode_Name",
                table: "Invoices",
                columns: new[] { "Company", "CustomerCode", "Name" },
                unique: true,
                filter: "\"Archived\" = 0");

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
                filter: "\"Archived\" = 0");
        }
    }
}
