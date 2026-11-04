using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class PreserveLegacyScreenFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Data_FixedInvoice",
                table: "Rules",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Data_CustomerDimension",
                table: "MasterData",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_EuVatNumber",
                table: "MasterData",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_LanguageCode",
                table: "MasterData",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_PostCode",
                table: "MasterData",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_VatPostingGroup",
                table: "MasterData",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "InvoiceDeadline",
                table: "InvoiceDetails",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InvoiceType",
                table: "InvoiceDetails",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PostalCity",
                table: "InvoiceDetails",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                table: "InvoiceDetails",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PostalCountry",
                table: "InvoiceDetails",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RecipientName",
                table: "InvoiceDetails",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RecipientPerson",
                table: "InvoiceDetails",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RegisteredAddress",
                table: "InvoiceDetails",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RegisteredPostCode",
                table: "InvoiceDetails",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "VatPostingGroup",
                table: "InvoiceDetails",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "RuleIdentity",
                columns: table => new
                {
                    Number = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleIdentity", x => x.Number);
                    table.ForeignKey(
                        name: "FK_RuleIdentity_Rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RuleIdentity_RuleId",
                table: "RuleIdentity",
                column: "RuleId",
                unique: true);
            migrationBuilder.Sql("INSERT INTO [RuleIdentity] ([RuleId]) SELECT [Id] FROM [Rules] ORDER BY [Id]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RuleIdentity");

            migrationBuilder.DropColumn(
                name: "Data_FixedInvoice",
                table: "Rules");

            migrationBuilder.DropColumn(
                name: "Data_CustomerDimension",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "Data_EuVatNumber",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "Data_LanguageCode",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "Data_PostCode",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "Data_VatPostingGroup",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "InvoiceDeadline",
                table: "InvoiceDetails");

            migrationBuilder.DropColumn(
                name: "InvoiceType",
                table: "InvoiceDetails");

            migrationBuilder.DropColumn(
                name: "PostalCity",
                table: "InvoiceDetails");

            migrationBuilder.DropColumn(
                name: "PostalCode",
                table: "InvoiceDetails");

            migrationBuilder.DropColumn(
                name: "PostalCountry",
                table: "InvoiceDetails");

            migrationBuilder.DropColumn(
                name: "RecipientName",
                table: "InvoiceDetails");

            migrationBuilder.DropColumn(
                name: "RecipientPerson",
                table: "InvoiceDetails");

            migrationBuilder.DropColumn(
                name: "RegisteredAddress",
                table: "InvoiceDetails");

            migrationBuilder.DropColumn(
                name: "RegisteredPostCode",
                table: "InvoiceDetails");

            migrationBuilder.DropColumn(
                name: "VatPostingGroup",
                table: "InvoiceDetails");
        }
    }
}
