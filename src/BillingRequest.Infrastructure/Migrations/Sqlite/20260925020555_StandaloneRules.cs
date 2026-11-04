using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class StandaloneRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "TemplateInvoiceId",
                table: "Rules",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Rules",
                type: "TEXT",
                maxLength: 200,
                nullable: false,
                collation: "NOCASE",
                oldClrType: typeof(string),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<Guid>(
                name: "Data_TemplateInvoiceId",
                table: "Rules",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "TEXT");

            migrationBuilder.AddColumn<string>(
                name: "Company",
                table: "Rules",
                type: "TEXT",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "Rules",
                type: "TEXT",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "RuleInvoiceDetails",
                columns: table => new
                {
                    RuleInputBillingRuleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    Company = table.Column<string>(type: "TEXT", nullable: false),
                    CustomerCode = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    CustomerName = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    InvoiceDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    PaymentDays = table.Column<int>(type: "INTEGER", nullable: false),
                    FixedDueDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    PeriodicSettlement = table.Column<bool>(type: "INTEGER", nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    PeriodEnd = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    PerformanceDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Currency = table.Column<string>(type: "TEXT", nullable: false),
                    AgreementCurrency = table.Column<string>(type: "TEXT", nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: false),
                    LanguageCode = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    HeaderText = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    ServiceDescription = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    CustomerDimension = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    VatNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    EuVatNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    RegisteredAddress = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    RegisteredPostCode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    VatPostingGroup = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    InvoiceDeadline = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    InvoiceType = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    RecipientName = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    RecipientPerson = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    PostalCountry = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    PostalCode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    PostalCity = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    AdminVatPercent = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: false),
                    AdminVatCode = table.Column<string>(type: "TEXT", maxLength: 15, nullable: false),
                    BlockedExport = table.Column<bool>(type: "INTEGER", nullable: false),
                    SendByPost = table.Column<bool>(type: "INTEGER", nullable: false),
                    RecipientEmail = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    PostalAddress = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Comment = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleInvoiceDetails", x => x.RuleInputBillingRuleId);
                    table.ForeignKey(
                        name: "FK_RuleInvoiceDetails_Rules_RuleInputBillingRuleId",
                        column: x => x.RuleInputBillingRuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RuleFixedAdminCosts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    JobNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    BudgetCode = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    NetAmount = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: false),
                    InvoiceInputRuleInputBillingRuleId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleFixedAdminCosts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RuleFixedAdminCosts_RuleInvoiceDetails_InvoiceInputRuleInputBillingRuleId",
                        column: x => x.InvoiceInputRuleInputBillingRuleId,
                        principalTable: "RuleInvoiceDetails",
                        principalColumn: "RuleInputBillingRuleId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RuleInvoiceLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Kind = table.Column<int>(type: "INTEGER", nullable: false),
                    JobNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    BudgetCode = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ResourceCode = table.Column<int>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Unit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Quantity = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: false),
                    VatPercent = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: false),
                    AdminPercent = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: false),
                    VatCode = table.Column<string>(type: "TEXT", maxLength: 15, nullable: false),
                    Currency = table.Column<string>(type: "TEXT", nullable: true),
                    ExchangeRate = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: true),
                    MergeGroup = table.Column<int>(type: "INTEGER", nullable: false),
                    InvoiceInputRuleInputBillingRuleId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleInvoiceLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RuleInvoiceLines_RuleInvoiceDetails_InvoiceInputRuleInputBillingRuleId",
                        column: x => x.InvoiceInputRuleInputBillingRuleId,
                        principalTable: "RuleInvoiceDetails",
                        principalColumn: "RuleInputBillingRuleId",
                        onDelete: ReferentialAction.Cascade);
                });

            // Existing template-backed rules become self-contained snapshots while retaining
            // their optional source link. This migration reads only the new application's schema.
            migrationBuilder.Sql("""
                UPDATE "Rules"
                SET "Company" = COALESCE((SELECT i."Company" FROM "Invoices" i WHERE i."Id" = "Rules"."TemplateInvoiceId"), ''),
                    "CreatedBy" = COALESCE((SELECT i."CreatedBy" FROM "Invoices" i WHERE i."Id" = "Rules"."TemplateInvoiceId"), 'migration:standalone-rules');

                INSERT INTO "RuleInvoiceDetails" ("RuleInputBillingRuleId", "Name", "Company", "CustomerCode", "CustomerName", "InvoiceDate", "PaymentDays", "FixedDueDate", "PeriodicSettlement", "PeriodStart", "PeriodEnd", "PerformanceDate", "Currency", "AgreementCurrency", "ExchangeRate", "LanguageCode", "HeaderText", "ServiceDescription", "CustomerDimension", "VatNumber", "EuVatNumber", "RegisteredAddress", "RegisteredPostCode", "VatPostingGroup", "InvoiceDeadline", "InvoiceType", "RecipientName", "RecipientPerson", "PostalCountry", "PostalCode", "PostalCity", "AdminVatPercent", "AdminVatCode", "BlockedExport", "SendByPost", "RecipientEmail", "PostalAddress", "Comment")
                SELECT r."Id", r."Name", d."Company", d."CustomerCode", d."CustomerName", d."InvoiceDate", d."PaymentDays", d."FixedDueDate", d."PeriodicSettlement", d."PeriodStart", d."PeriodEnd", d."PerformanceDate", d."Currency", d."AgreementCurrency", d."ExchangeRate", d."LanguageCode", d."HeaderText", d."ServiceDescription", d."CustomerDimension", d."VatNumber", d."EuVatNumber", d."RegisteredAddress", d."RegisteredPostCode", d."VatPostingGroup", d."InvoiceDeadline", d."InvoiceType", d."RecipientName", d."RecipientPerson", d."PostalCountry", d."PostalCode", d."PostalCity", d."AdminVatPercent", d."AdminVatCode", d."BlockedExport", d."SendByPost", d."RecipientEmail", d."PostalAddress", d."Comment"
                FROM "Rules" r JOIN "InvoiceDetails" d ON d."InvoiceId" = r."TemplateInvoiceId";

                INSERT INTO "RuleInvoiceLines" ("Kind", "JobNumber", "BudgetCode", "ResourceCode", "Description", "Unit", "Quantity", "UnitPrice", "VatPercent", "AdminPercent", "VatCode", "Currency", "ExchangeRate", "MergeGroup", "InvoiceInputRuleInputBillingRuleId")
                SELECT l."Kind", l."JobNumber", l."BudgetCode", l."ResourceCode", l."Description", l."Unit", l."Quantity", l."UnitPrice", l."VatPercent", l."AdminPercent", l."VatCode", l."Currency", l."ExchangeRate", l."MergeGroup", r."Id"
                FROM "Rules" r JOIN "InvoiceLines" l ON l."InvoiceInputInvoiceId" = r."TemplateInvoiceId";

                INSERT INTO "RuleFixedAdminCosts" ("JobNumber", "BudgetCode", "NetAmount", "InvoiceInputRuleInputBillingRuleId")
                SELECT c."JobNumber", c."BudgetCode", c."NetAmount", r."Id"
                FROM "Rules" r JOIN "FixedAdminCosts" c ON c."InvoiceInputInvoiceId" = r."TemplateInvoiceId";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Rules_Company_Name",
                table: "Rules",
                columns: new[] { "Company", "Name" },
                unique: true,
                filter: "\"Archived\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_RuleFixedAdminCosts_InvoiceInputRuleInputBillingRuleId",
                table: "RuleFixedAdminCosts",
                column: "InvoiceInputRuleInputBillingRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleInvoiceLines_InvoiceInputRuleInputBillingRuleId",
                table: "RuleInvoiceLines",
                column: "InvoiceInputRuleInputBillingRuleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RuleFixedAdminCosts");

            migrationBuilder.DropTable(
                name: "RuleInvoiceLines");

            migrationBuilder.DropTable(
                name: "RuleInvoiceDetails");

            migrationBuilder.DropIndex(
                name: "IX_Rules_Company_Name",
                table: "Rules");

            migrationBuilder.DropColumn(
                name: "Company",
                table: "Rules");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "Rules");

            migrationBuilder.AlterColumn<Guid>(
                name: "TemplateInvoiceId",
                table: "Rules",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Rules",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 200,
                oldCollation: "NOCASE");

            migrationBuilder.AlterColumn<Guid>(
                name: "Data_TemplateInvoiceId",
                table: "Rules",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "TEXT",
                oldNullable: true);
        }
    }
}
