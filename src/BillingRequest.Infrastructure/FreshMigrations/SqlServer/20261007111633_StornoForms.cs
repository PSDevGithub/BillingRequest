using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.FreshMigrations.SqlServer
{
    /// <inheritdoc />
    public partial class StornoForms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FormType",
                table: "Invoices",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "InvoiceReceivedByCustomer",
                table: "Invoices",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalInvoiceNumber",
                table: "Invoices",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ReasonOfModification",
                table: "Invoices",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "InvoiceCorrections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalInvoiceId = table.Column<int>(type: "int", nullable: false),
                    StornoInvoiceId = table.Column<int>(type: "int", nullable: false),
                    NewInvoiceId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceCorrections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoiceCorrections_Invoices_NewInvoiceId",
                        column: x => x.NewInvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InvoiceCorrections_Invoices_OriginalInvoiceId",
                        column: x => x.OriginalInvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InvoiceCorrections_Invoices_StornoInvoiceId",
                        column: x => x.StornoInvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceCorrections_NewInvoiceId",
                table: "InvoiceCorrections",
                column: "NewInvoiceId",
                unique: true,
                filter: "[NewInvoiceId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceCorrections_OriginalInvoiceId",
                table: "InvoiceCorrections",
                column: "OriginalInvoiceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceCorrections_StornoInvoiceId",
                table: "InvoiceCorrections",
                column: "StornoInvoiceId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvoiceCorrections");

            migrationBuilder.DropColumn(
                name: "FormType",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "InvoiceReceivedByCustomer",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "OriginalInvoiceNumber",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "ReasonOfModification",
                table: "Invoices");
        }
    }
}
