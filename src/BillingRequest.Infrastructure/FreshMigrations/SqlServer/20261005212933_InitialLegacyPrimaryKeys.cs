using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.FreshMigrations.SqlServer
{
    /// <inheritdoc />
    public partial class InitialLegacyPrimaryKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.CreateTable(
                name: "BackgroundLeases",
                columns: table => new
                {
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Owner = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LeaseUntil = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BackgroundLeases", x => x.Name);
                });

            migrationBuilder.CreateTable(
                name: "ExchangeRates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Company = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    HufPerUnit = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastSyncedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExchangeRates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExportBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Actor = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InvoiceCount = table.Column<int>(type: "int", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExportBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Forecasts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Data_Company = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Data_JobNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Data_ResourceCode = table.Column<int>(type: "int", nullable: false),
                    Data_Month = table.Column<DateOnly>(type: "date", nullable: false),
                    Data_Currency = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    Data_Amount = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    Data_ActualAmount = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ExternalOperationId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SourceModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastSyncedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Forecasts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IntegrationRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LedgerCompleted = table.Column<int>(type: "int", nullable: false),
                    DocumentsAttached = table.Column<int>(type: "int", nullable: false),
                    PlanningUpserted = table.Column<int>(type: "int", nullable: false),
                    Unchanged = table.Column<int>(type: "int", nullable: false),
                    Errors = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegrationRuns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JobAccess",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Company = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    JobNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CanEdit = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobAccess", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LegacyImportRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PackageId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PackageHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Imported = table.Column<int>(type: "int", nullable: false),
                    Unchanged = table.Column<int>(type: "int", nullable: false),
                    Errors = table.Column<int>(type: "int", nullable: false),
                    Checkpoint = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyImportRuns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Data_Kind = table.Column<int>(type: "int", nullable: false),
                    Data_Company = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Data_Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Data_Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Data_Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Data_CustomerCode = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Data_JobCategory = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Data_VatNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Data_EuVatNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Data_PostCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Data_LanguageCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Data_VatPostingGroup = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Data_CustomerDimension = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Data_PaymentTerm = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Data_NumericValue = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: true),
                    Data_Active = table.Column<bool>(type: "bit", nullable: false),
                    Data_ManagerId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Data_ManagerName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Data_RegionalManagerId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Data_RegionalManagerName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Data_SeniorId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Data_SeniorName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Data_InvoiceResponsibleId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Data_InvoiceResponsibleName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SourceHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SourceModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastSyncedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MasterData", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReferenceSyncRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Inserted = table.Column<int>(type: "int", nullable: false),
                    Updated = table.Column<int>(type: "int", nullable: false),
                    Inactivated = table.Column<int>(type: "int", nullable: false),
                    Unchanged = table.Column<int>(type: "int", nullable: false),
                    Errors = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferenceSyncRuns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserProfiles",
                columns: table => new
                {
                    Subject = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    LegacyUserType = table.Column<int>(type: "int", nullable: false),
                    LegacyStaffRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsRegisteredOverride = table.Column<bool>(type: "bit", nullable: false),
                    LastSyncedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserProfiles", x => x.Subject);
                });

            migrationBuilder.CreateTable(
                name: "IntegrationErrors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Area = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OperationId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegrationErrors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IntegrationErrors_IntegrationRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "IntegrationRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LegacyImportErrors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LegacyId = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyImportErrors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyImportErrors_LegacyImportRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "LegacyImportRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LegacyImportMappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PackageId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LegacyId = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    TargetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TargetLegacyId = table.Column<int>(type: "int", nullable: true),
                    SourceHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ImportedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyImportMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyImportMappings_LegacyImportRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "LegacyImportRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReferenceSyncErrors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Scope = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SourceKey = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferenceSyncErrors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReferenceSyncErrors_ReferenceSyncRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "ReferenceSyncRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Attachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceId = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    Length = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UploadedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ExternalOperationId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attachments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuditEntry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceId = table.Column<int>(type: "int", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Actor = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Snapshot = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEntry", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DispatchMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceId = table.Column<int>(type: "int", nullable: false),
                    Recipient = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    State = table.Column<int>(type: "int", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    LastError = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastAttemptAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    NextAttemptAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LeaseOwner = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LeaseUntil = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DispatchMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FixedAdminCosts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BudgetCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NetAmount = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    InvoiceInputInvoiceId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixedAdminCosts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceDetails",
                columns: table => new
                {
                    InvoiceId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Company = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CustomerCode = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CustomerName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    InvoiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PaymentTermCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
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
                    PostalCountry = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PostalCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PostalCity = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AdminVatPercent = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    AdminVatCode = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    AdminMergeGroup = table.Column<int>(type: "int", nullable: false),
                    BlockedExport = table.Column<bool>(type: "bit", nullable: false),
                    ForecastAccepted = table.Column<bool>(type: "bit", nullable: false),
                    SendByPost = table.Column<bool>(type: "bit", nullable: false),
                    RecipientEmail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PostalAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceDetails", x => x.InvoiceId);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceLines",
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
                    InvoiceInputInvoiceId = table.Column<int>(type: "int", nullable: false)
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
                name: "Invoices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false, collation: "Latin1_General_100_CI_AS"),
                    CustomerName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CustomerCode = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Latin1_General_100_CI_AS"),
                    Company = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    InvoiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PerformanceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Archived = table.Column<bool>(type: "bit", nullable: false),
                    SendByPost = table.Column<bool>(type: "bit", nullable: false),
                    Posted = table.Column<bool>(type: "bit", nullable: false),
                    RuleId = table.Column<int>(type: "int", nullable: true),
                    GenerationKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Totals = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CalculationVersion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ExternalId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DocumentNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ExportBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false, collation: "Latin1_General_100_CI_AS"),
                    Company = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TemplateInvoiceId = table.Column<int>(type: "int", nullable: true),
                    Data_Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Data_TemplateInvoiceId = table.Column<int>(type: "int", nullable: true),
                    Data_StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Data_EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Data_InvoiceDay = table.Column<int>(type: "int", nullable: false),
                    Data_FrequencyMonths = table.Column<int>(type: "int", nullable: false),
                    Data_CreateDaysBefore = table.Column<int>(type: "int", nullable: false),
                    Data_Active = table.Column<bool>(type: "bit", nullable: false),
                    Data_UseLegacyCalendar = table.Column<bool>(type: "bit", nullable: false),
                    Data_FixedInvoice = table.Column<bool>(type: "bit", nullable: false),
                    Data_LegacyFrequencyId = table.Column<int>(type: "int", nullable: false),
                    Data_InvoiceMonth = table.Column<int>(type: "int", nullable: false),
                    Data_DeadlineFlag = table.Column<int>(type: "int", nullable: false),
                    Archived = table.Column<bool>(type: "bit", nullable: false)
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
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleId = table.Column<int>(type: "int", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Actor = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Snapshot = table.Column<string>(type: "nvarchar(max)", nullable: false)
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
                name: "RuleInvoiceDetails",
                columns: table => new
                {
                    RuleInputBillingRuleId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Company = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CustomerCode = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CustomerName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    InvoiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PaymentTermCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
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
                    PostalCountry = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PostalCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PostalCity = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AdminVatPercent = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    AdminVatCode = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    AdminMergeGroup = table.Column<int>(type: "int", nullable: false),
                    BlockedExport = table.Column<bool>(type: "bit", nullable: false),
                    ForecastAccepted = table.Column<bool>(type: "bit", nullable: false),
                    SendByPost = table.Column<bool>(type: "bit", nullable: false),
                    RecipientEmail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PostalAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(max)", nullable: false)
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
                name: "RuleJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleId = table.Column<int>(type: "int", nullable: false),
                    JobNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LegacyJobId = table.Column<int>(type: "int", nullable: true),
                    Obsolete = table.Column<bool>(type: "bit", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleJobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RuleJobs_Rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RuleStatuses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleId = table.Column<int>(type: "int", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: false)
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

            migrationBuilder.CreateTable(
                name: "RuleFixedAdminCosts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BudgetCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NetAmount = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    InvoiceInputRuleInputBillingRuleId = table.Column<int>(type: "int", nullable: false)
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
                    InvoiceInputRuleInputBillingRuleId = table.Column<int>(type: "int", nullable: false)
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

            migrationBuilder.CreateTable(
                name: "RuleJobHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleId = table.Column<int>(type: "int", nullable: false),
                    JobNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Obsolete = table.Column<bool>(type: "bit", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    Actor = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleJobHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RuleJobHistory_RuleJobs_RuleJobId",
                        column: x => x.RuleJobId,
                        principalTable: "RuleJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "BackgroundLeases",
                columns: new[] { "Name", "LeaseUntil", "Owner" },
                values: new object[] { "generation", null, null });

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentDrafts_ExpiresAt",
                table: "AttachmentDrafts",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentDrafts_Owner_SetId",
                table: "AttachmentDrafts",
                columns: new[] { "Owner", "SetId" });

            migrationBuilder.CreateIndex(
                name: "IX_Attachments_InvoiceId",
                table: "Attachments",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Attachments_SourceSystem_ExternalOperationId",
                table: "Attachments",
                columns: new[] { "SourceSystem", "ExternalOperationId" },
                unique: true,
                filter: "[ExternalOperationId] <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntry_InvoiceId",
                table: "AuditEntry",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_DispatchMessages_IdempotencyKey",
                table: "DispatchMessages",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DispatchMessages_InvoiceId",
                table: "DispatchMessages",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_DispatchMessages_State_NextAttemptAt_LeaseUntil",
                table: "DispatchMessages",
                columns: new[] { "State", "NextAttemptAt", "LeaseUntil" });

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
                name: "IX_Forecasts_SourceSystem_ExternalOperationId",
                table: "Forecasts",
                columns: new[] { "SourceSystem", "ExternalOperationId" },
                unique: true,
                filter: "[ExternalOperationId] <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationErrors_RunId",
                table: "IntegrationErrors",
                column: "RunId");

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationRuns_StartedAt",
                table: "IntegrationRuns",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceLines_InvoiceInputInvoiceId",
                table: "InvoiceLines",
                column: "InvoiceInputInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_Archived_InvoiceDate",
                table: "Invoices",
                columns: new[] { "Archived", "InvoiceDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_Company_CustomerCode_Name",
                table: "Invoices",
                columns: new[] { "Company", "CustomerCode", "Name" },
                filter: "[Archived] = 0");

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
                name: "IX_LegacyImportErrors_RunId",
                table: "LegacyImportErrors",
                column: "RunId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyImportMappings_PackageId_EntityType_LegacyId",
                table: "LegacyImportMappings",
                columns: new[] { "PackageId", "EntityType", "LegacyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyImportMappings_RunId",
                table: "LegacyImportMappings",
                column: "RunId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyImportMappings_TargetId",
                table: "LegacyImportMappings",
                column: "TargetId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyImportRuns_StartedAt",
                table: "LegacyImportRuns",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_MasterData_Data_Kind_Data_Company_Data_Code",
                table: "MasterData",
                columns: new[] { "Data_Kind", "Data_Company", "Data_Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReferenceSyncErrors_RunId",
                table: "ReferenceSyncErrors",
                column: "RunId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferenceSyncRuns_StartedAt",
                table: "ReferenceSyncRuns",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_RuleFixedAdminCosts_InvoiceInputRuleInputBillingRuleId",
                table: "RuleFixedAdminCosts",
                column: "InvoiceInputRuleInputBillingRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleHistory_RuleId",
                table: "RuleHistory",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleInvoiceLines_InvoiceInputRuleInputBillingRuleId",
                table: "RuleInvoiceLines",
                column: "InvoiceInputRuleInputBillingRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleJobHistory_RuleId_At",
                table: "RuleJobHistory",
                columns: new[] { "RuleId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_RuleJobHistory_RuleJobId",
                table: "RuleJobHistory",
                column: "RuleJobId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleJobs_RuleId_JobNumber",
                table: "RuleJobs",
                columns: new[] { "RuleId", "JobNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Rules_Company_Name",
                table: "Rules",
                columns: new[] { "Company", "Name" },
                filter: "[Archived] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Rules_TemplateInvoiceId",
                table: "Rules",
                column: "TemplateInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleStatuses_RuleId_Sequence",
                table: "RuleStatuses",
                columns: new[] { "RuleId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_UserName",
                table: "UserProfiles",
                column: "UserName");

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
                name: "AttachmentDrafts");

            migrationBuilder.DropTable(
                name: "Attachments");

            migrationBuilder.DropTable(
                name: "AuditEntry");

            migrationBuilder.DropTable(
                name: "BackgroundLeases");

            migrationBuilder.DropTable(
                name: "DispatchMessages");

            migrationBuilder.DropTable(
                name: "ExchangeRates");

            migrationBuilder.DropTable(
                name: "FixedAdminCosts");

            migrationBuilder.DropTable(
                name: "Forecasts");

            migrationBuilder.DropTable(
                name: "IntegrationErrors");

            migrationBuilder.DropTable(
                name: "InvoiceLines");

            migrationBuilder.DropTable(
                name: "JobAccess");

            migrationBuilder.DropTable(
                name: "LegacyImportErrors");

            migrationBuilder.DropTable(
                name: "LegacyImportMappings");

            migrationBuilder.DropTable(
                name: "MasterData");

            migrationBuilder.DropTable(
                name: "ReferenceSyncErrors");

            migrationBuilder.DropTable(
                name: "RuleFixedAdminCosts");

            migrationBuilder.DropTable(
                name: "RuleHistory");

            migrationBuilder.DropTable(
                name: "RuleInvoiceLines");

            migrationBuilder.DropTable(
                name: "RuleJobHistory");

            migrationBuilder.DropTable(
                name: "RuleStatuses");

            migrationBuilder.DropTable(
                name: "UserProfiles");

            migrationBuilder.DropTable(
                name: "IntegrationRuns");

            migrationBuilder.DropTable(
                name: "InvoiceDetails");

            migrationBuilder.DropTable(
                name: "LegacyImportRuns");

            migrationBuilder.DropTable(
                name: "ReferenceSyncRuns");

            migrationBuilder.DropTable(
                name: "RuleInvoiceDetails");

            migrationBuilder.DropTable(
                name: "RuleJobs");

            migrationBuilder.DropTable(
                name: "Invoices");

            migrationBuilder.DropTable(
                name: "ExportBatches");

            migrationBuilder.DropTable(
                name: "Rules");
        }
    }
}
