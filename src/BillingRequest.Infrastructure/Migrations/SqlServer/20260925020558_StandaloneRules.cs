using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.SqlServer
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
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Rules",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                collation: "Latin1_General_100_CI_AS",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<Guid>(
                name: "Data_TemplateInvoiceId",
                table: "Rules",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<string>(
                name: "Company",
                table: "Rules",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "Rules",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "RuleInvoiceDetails",
                columns: table => new
                {
                    RuleInputBillingRuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Company = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CustomerCode = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CustomerName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    InvoiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PaymentDays = table.Column<int>(type: "int", nullable: false),
                    FixedDueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PeriodicSettlement = table.Column<bool>(type: "bit", nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: true),
                    PeriodEnd = table.Column<DateOnly>(type: "date", nullable: true),
                    PerformanceDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AgreementCurrency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    LanguageCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    HeaderText = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    ServiceDescription = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    CustomerDimension = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    VatNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EuVatNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RegisteredAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    RegisteredPostCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VatPostingGroup = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    InvoiceDeadline = table.Column<DateOnly>(type: "date", nullable: true),
                    InvoiceType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    RecipientName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    RecipientPerson = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PostalCountry = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PostalCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PostalCity = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AdminVatPercent = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    AdminVatCode = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    BlockedExport = table.Column<bool>(type: "bit", nullable: false),
                    SendByPost = table.Column<bool>(type: "bit", nullable: false),
                    RecipientEmail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PostalAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false)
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
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BudgetCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NetAmount = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    InvoiceInputRuleInputBillingRuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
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
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    JobNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BudgetCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ResourceCode = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    VatPercent = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    AdminPercent = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    VatCode = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExchangeRate = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: true),
                    MergeGroup = table.Column<int>(type: "int", nullable: false),
                    InvoiceInputRuleInputBillingRuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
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

            migrationBuilder.Sql("""
                UPDATE r
                SET r.[Company] = COALESCE(i.[Company], ''),
                    r.[CreatedBy] = COALESCE(i.[CreatedBy], 'migration:standalone-rules')
                FROM [Rules] r LEFT JOIN [Invoices] i ON i.[Id] = r.[TemplateInvoiceId];

                INSERT INTO [RuleInvoiceDetails] ([RuleInputBillingRuleId], [Name], [Company], [CustomerCode], [CustomerName], [InvoiceDate], [PaymentDays], [FixedDueDate], [PeriodicSettlement], [PeriodStart], [PeriodEnd], [PerformanceDate], [Currency], [AgreementCurrency], [ExchangeRate], [LanguageCode], [HeaderText], [ServiceDescription], [CustomerDimension], [VatNumber], [EuVatNumber], [RegisteredAddress], [RegisteredPostCode], [VatPostingGroup], [InvoiceDeadline], [InvoiceType], [RecipientName], [RecipientPerson], [PostalCountry], [PostalCode], [PostalCity], [AdminVatPercent], [AdminVatCode], [BlockedExport], [SendByPost], [RecipientEmail], [PostalAddress], [Comment])
                SELECT r.[Id], r.[Name], d.[Company], d.[CustomerCode], d.[CustomerName], d.[InvoiceDate], d.[PaymentDays], d.[FixedDueDate], d.[PeriodicSettlement], d.[PeriodStart], d.[PeriodEnd], d.[PerformanceDate], d.[Currency], d.[AgreementCurrency], d.[ExchangeRate], d.[LanguageCode], d.[HeaderText], d.[ServiceDescription], d.[CustomerDimension], d.[VatNumber], d.[EuVatNumber], d.[RegisteredAddress], d.[RegisteredPostCode], d.[VatPostingGroup], d.[InvoiceDeadline], d.[InvoiceType], d.[RecipientName], d.[RecipientPerson], d.[PostalCountry], d.[PostalCode], d.[PostalCity], d.[AdminVatPercent], d.[AdminVatCode], d.[BlockedExport], d.[SendByPost], d.[RecipientEmail], d.[PostalAddress], d.[Comment]
                FROM [Rules] r JOIN [InvoiceDetails] d ON d.[InvoiceId] = r.[TemplateInvoiceId];

                INSERT INTO [RuleInvoiceLines] ([Kind], [JobNumber], [BudgetCode], [ResourceCode], [Description], [Unit], [Quantity], [UnitPrice], [VatPercent], [AdminPercent], [VatCode], [Currency], [ExchangeRate], [MergeGroup], [InvoiceInputRuleInputBillingRuleId])
                SELECT l.[Kind], l.[JobNumber], l.[BudgetCode], l.[ResourceCode], l.[Description], l.[Unit], l.[Quantity], l.[UnitPrice], l.[VatPercent], l.[AdminPercent], l.[VatCode], l.[Currency], l.[ExchangeRate], l.[MergeGroup], r.[Id]
                FROM [Rules] r JOIN [InvoiceLines] l ON l.[InvoiceInputInvoiceId] = r.[TemplateInvoiceId];

                INSERT INTO [RuleFixedAdminCosts] ([JobNumber], [BudgetCode], [NetAmount], [InvoiceInputRuleInputBillingRuleId])
                SELECT c.[JobNumber], c.[BudgetCode], c.[NetAmount], r.[Id]
                FROM [Rules] r JOIN [FixedAdminCosts] c ON c.[InvoiceInputInvoiceId] = r.[TemplateInvoiceId];
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Rules_Company_Name",
                table: "Rules",
                columns: new[] { "Company", "Name" },
                unique: true,
                filter: "[Archived] = 0");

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
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Rules",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldCollation: "Latin1_General_100_CI_AS");

            migrationBuilder.AlterColumn<Guid>(
                name: "Data_TemplateInvoiceId",
                table: "Rules",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}
