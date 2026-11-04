using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class InitialRefactoring : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExchangeRates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Company = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Currency = table.Column<string>(type: "TEXT", maxLength: 11, nullable: false),
                    Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    HufPerUnit = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExchangeRates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExportBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    FileName = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Actor = table.Column<string>(type: "TEXT", nullable: false),
                    InvoiceCount = table.Column<int>(type: "INTEGER", nullable: false),
                    Sha256 = table.Column<string>(type: "TEXT", nullable: false),
                    Content = table.Column<byte[]>(type: "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExportBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Forecasts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Data_Company = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Data_JobNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Data_ResourceCode = table.Column<int>(type: "INTEGER", nullable: false),
                    Data_Month = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Data_Currency = table.Column<string>(type: "TEXT", maxLength: 11, nullable: false),
                    Data_Amount = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: false),
                    Data_ActualAmount = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Forecasts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JobAccess",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Subject = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Company = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    JobNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    CanEdit = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobAccess", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Version = table.Column<long>(type: "INTEGER", nullable: false),
                    Data_Kind = table.Column<int>(type: "INTEGER", nullable: false),
                    Data_Company = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Data_Code = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Data_Name = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    Data_Address = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Data_CustomerCode = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Data_VatNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Data_PaymentTerm = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Data_NumericValue = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: true),
                    Data_Active = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MasterData", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Attachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    FileName = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    ContentType = table.Column<string>(type: "TEXT", nullable: false),
                    Content = table.Column<byte[]>(type: "BLOB", nullable: false),
                    Length = table.Column<long>(type: "INTEGER", nullable: false),
                    Sha256 = table.Column<string>(type: "TEXT", nullable: false),
                    UploadedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    UploadedBy = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attachments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuditEntry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Actor = table.Column<string>(type: "TEXT", nullable: false),
                    Action = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Snapshot = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEntry", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DispatchMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Recipient = table.Column<string>(type: "TEXT", nullable: false),
                    Subject = table.Column<string>(type: "TEXT", nullable: false),
                    Body = table.Column<string>(type: "TEXT", nullable: false),
                    State = table.Column<int>(type: "INTEGER", nullable: false),
                    Attempts = table.Column<int>(type: "INTEGER", nullable: false),
                    LastError = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    Version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DispatchMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FixedAdminCosts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    JobNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    BudgetCode = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    NetAmount = table.Column<decimal>(type: "TEXT", precision: 28, scale: 8, nullable: false),
                    InvoiceInputInvoiceId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixedAdminCosts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceDetails",
                columns: table => new
                {
                    InvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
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
                    table.PrimaryKey("PK_InvoiceDetails", x => x.InvoiceId);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceLines",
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
                    InvoiceInputInvoiceId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoiceLines_InvoiceDetails_InvoiceInputInvoiceId",
                        column: x => x.InvoiceInputInvoiceId,
                        principalTable: "InvoiceDetails",
                        principalColumn: "InvoiceId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceIdentity",
                columns: table => new
                {
                    Number = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    InvoiceId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceIdentity", x => x.Number);
                });

            migrationBuilder.CreateTable(
                name: "Invoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Version = table.Column<long>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false, collation: "NOCASE"),
                    CustomerName = table.Column<string>(type: "TEXT", nullable: false),
                    Company = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    InvoiceDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Currency = table.Column<string>(type: "TEXT", maxLength: 11, nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    Archived = table.Column<bool>(type: "INTEGER", nullable: false),
                    SendByPost = table.Column<bool>(type: "INTEGER", nullable: false),
                    Posted = table.Column<bool>(type: "INTEGER", nullable: false),
                    RuleId = table.Column<Guid>(type: "TEXT", nullable: true),
                    GenerationKey = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    Totals = table.Column<string>(type: "TEXT", nullable: false),
                    CalculationVersion = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: false),
                    ExternalId = table.Column<string>(type: "TEXT", nullable: false),
                    DocumentNumber = table.Column<string>(type: "TEXT", nullable: false),
                    ExportBatchId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invoices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Invoices_ExportBatches_ExportBatchId",
                        column: x => x.ExportBatchId,
                        principalTable: "ExportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Rules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Version = table.Column<long>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    TemplateInvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Data_Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Data_TemplateInvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Data_StartDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Data_EndDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Data_InvoiceDay = table.Column<int>(type: "INTEGER", nullable: false),
                    Data_FrequencyMonths = table.Column<int>(type: "INTEGER", nullable: false),
                    Data_CreateDaysBefore = table.Column<int>(type: "INTEGER", nullable: false),
                    Data_Active = table.Column<bool>(type: "INTEGER", nullable: false),
                    Data_UseLegacyCalendar = table.Column<bool>(type: "INTEGER", nullable: false),
                    Data_LegacyFrequencyId = table.Column<int>(type: "INTEGER", nullable: false),
                    Data_InvoiceMonth = table.Column<int>(type: "INTEGER", nullable: false),
                    Data_DeadlineFlag = table.Column<int>(type: "INTEGER", nullable: false),
                    Archived = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Rules_Invoices_TemplateInvoiceId",
                        column: x => x.TemplateInvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RuleHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    RuleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Actor = table.Column<string>(type: "TEXT", nullable: false),
                    Action = table.Column<string>(type: "TEXT", nullable: false),
                    Snapshot = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RuleHistory_Rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RuleStatuses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    RuleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Active = table.Column<bool>(type: "INTEGER", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Sequence = table.Column<long>(type: "INTEGER", nullable: false),
                    Reason = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleStatuses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RuleStatuses_Rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Attachments_InvoiceId",
                table: "Attachments",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntry_InvoiceId",
                table: "AuditEntry",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_DispatchMessages_InvoiceId",
                table: "DispatchMessages",
                column: "InvoiceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExchangeRates_Company_Currency_Date",
                table: "ExchangeRates",
                columns: new[] { "Company", "Currency", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FixedAdminCosts_InvoiceInputInvoiceId",
                table: "FixedAdminCosts",
                column: "InvoiceInputInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Forecasts_Data_Company_Data_JobNumber_Data_ResourceCode_Data_Month_Data_Currency",
                table: "Forecasts",
                columns: new[] { "Data_Company", "Data_JobNumber", "Data_ResourceCode", "Data_Month", "Data_Currency" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceIdentity_InvoiceId",
                table: "InvoiceIdentity",
                column: "InvoiceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceLines_InvoiceInputInvoiceId",
                table: "InvoiceLines",
                column: "InvoiceInputInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_Archived_InvoiceDate",
                table: "Invoices",
                columns: new[] { "Archived", "InvoiceDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_Company_Name",
                table: "Invoices",
                columns: new[] { "Company", "Name" },
                unique: true,
                filter: "\"Archived\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_ExportBatchId",
                table: "Invoices",
                column: "ExportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_GenerationKey",
                table: "Invoices",
                column: "GenerationKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_RuleId",
                table: "Invoices",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_JobAccess_Subject_Company_JobNumber",
                table: "JobAccess",
                columns: new[] { "Subject", "Company", "JobNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MasterData_Data_Kind_Data_Company_Data_Code",
                table: "MasterData",
                columns: new[] { "Data_Kind", "Data_Company", "Data_Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RuleHistory_RuleId",
                table: "RuleHistory",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_Rules_TemplateInvoiceId",
                table: "Rules",
                column: "TemplateInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleStatuses_RuleId_Sequence",
                table: "RuleStatuses",
                columns: new[] { "RuleId", "Sequence" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Attachments_Invoices_InvoiceId",
                table: "Attachments",
                column: "InvoiceId",
                principalTable: "Invoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AuditEntry_Invoices_InvoiceId",
                table: "AuditEntry",
                column: "InvoiceId",
                principalTable: "Invoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DispatchMessages_Invoices_InvoiceId",
                table: "DispatchMessages",
                column: "InvoiceId",
                principalTable: "Invoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FixedAdminCosts_InvoiceDetails_InvoiceInputInvoiceId",
                table: "FixedAdminCosts",
                column: "InvoiceInputInvoiceId",
                principalTable: "InvoiceDetails",
                principalColumn: "InvoiceId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_InvoiceDetails_Invoices_InvoiceId",
                table: "InvoiceDetails",
                column: "InvoiceId",
                principalTable: "Invoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_InvoiceIdentity_Invoices_InvoiceId",
                table: "InvoiceIdentity",
                column: "InvoiceId",
                principalTable: "Invoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_Rules_RuleId",
                table: "Invoices",
                column: "RuleId",
                principalTable: "Rules",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Rules_Invoices_TemplateInvoiceId",
                table: "Rules");

            migrationBuilder.DropTable(
                name: "Attachments");

            migrationBuilder.DropTable(
                name: "AuditEntry");

            migrationBuilder.DropTable(
                name: "DispatchMessages");

            migrationBuilder.DropTable(
                name: "ExchangeRates");

            migrationBuilder.DropTable(
                name: "FixedAdminCosts");

            migrationBuilder.DropTable(
                name: "Forecasts");

            migrationBuilder.DropTable(
                name: "InvoiceIdentity");

            migrationBuilder.DropTable(
                name: "InvoiceLines");

            migrationBuilder.DropTable(
                name: "JobAccess");

            migrationBuilder.DropTable(
                name: "MasterData");

            migrationBuilder.DropTable(
                name: "RuleHistory");

            migrationBuilder.DropTable(
                name: "RuleStatuses");

            migrationBuilder.DropTable(
                name: "InvoiceDetails");

            migrationBuilder.DropTable(
                name: "Invoices");

            migrationBuilder.DropTable(
                name: "ExportBatches");

            migrationBuilder.DropTable(
                name: "Rules");
        }
    }
}
