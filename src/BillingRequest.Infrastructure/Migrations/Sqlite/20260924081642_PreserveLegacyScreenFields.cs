using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.Sqlite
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
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Data_CustomerDimension",
                table: "MasterData",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_EuVatNumber",
                table: "MasterData",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_LanguageCode",
                table: "MasterData",
                type: "TEXT",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_PostCode",
                table: "MasterData",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_VatPostingGroup",
                table: "MasterData",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "InvoiceDeadline",
                table: "InvoiceDetails",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InvoiceType",
                table: "InvoiceDetails",
                type: "TEXT",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PostalCity",
                table: "InvoiceDetails",
                type: "TEXT",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                table: "InvoiceDetails",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PostalCountry",
                table: "InvoiceDetails",
                type: "TEXT",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RecipientName",
                table: "InvoiceDetails",
                type: "TEXT",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RecipientPerson",
                table: "InvoiceDetails",
                type: "TEXT",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RegisteredAddress",
                table: "InvoiceDetails",
                type: "TEXT",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RegisteredPostCode",
                table: "InvoiceDetails",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "VatPostingGroup",
                table: "InvoiceDetails",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "RuleIdentity",
                columns: table => new
                {
                    Number = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RuleId = table.Column<Guid>(type: "TEXT", nullable: false)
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
