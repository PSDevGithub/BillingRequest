using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace BillingRequest.Infrastructure.Migrations.SqlServer;

public partial class ExternalOperationsIntegration : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>("ExternalOperationId", "Forecasts", "nvarchar(200)", maxLength: 200, nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<DateTimeOffset>("LastSyncedAt", "Forecasts", "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>("SourceModifiedAt", "Forecasts", "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<string>("SourceSystem", "Forecasts", "nvarchar(100)", maxLength: 100, nullable: false, defaultValue: "Manual");
        migrationBuilder.AddColumn<string>("ExternalOperationId", "Attachments", "nvarchar(200)", maxLength: 200, nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>("SourceSystem", "Attachments", "nvarchar(100)", maxLength: 100, nullable: false, defaultValue: "Manual");
        migrationBuilder.CreateTable("IntegrationRuns", table => new { Id = table.Column<Guid>("uniqueidentifier", nullable: false), SourceSystem = table.Column<string>("nvarchar(100)", maxLength: 100, nullable: false), Status = table.Column<int>("int", nullable: false), StartedAt = table.Column<DateTimeOffset>("datetimeoffset", nullable: false), CompletedAt = table.Column<DateTimeOffset>("datetimeoffset", nullable: true), LedgerCompleted = table.Column<int>("int", nullable: false), DocumentsAttached = table.Column<int>("int", nullable: false), PlanningUpserted = table.Column<int>("int", nullable: false), Unchanged = table.Column<int>("int", nullable: false), Errors = table.Column<int>("int", nullable: false), Message = table.Column<string>("nvarchar(1000)", maxLength: 1000, nullable: false) }, constraints: table => table.PrimaryKey("PK_IntegrationRuns", x => x.Id));
        migrationBuilder.CreateTable("IntegrationErrors", table => new { Id = table.Column<Guid>("uniqueidentifier", nullable: false), RunId = table.Column<Guid>("uniqueidentifier", nullable: false), Area = table.Column<string>("nvarchar(100)", maxLength: 100, nullable: false), OperationId = table.Column<string>("nvarchar(200)", maxLength: 200, nullable: false), Message = table.Column<string>("nvarchar(1000)", maxLength: 1000, nullable: false) }, constraints: table => { table.PrimaryKey("PK_IntegrationErrors", x => x.Id); table.ForeignKey("FK_IntegrationErrors_IntegrationRuns_RunId", x => x.RunId, "IntegrationRuns", "Id", onDelete: ReferentialAction.Cascade); });
        migrationBuilder.CreateIndex("IX_Forecasts_SourceSystem_ExternalOperationId", "Forecasts", new[] { "SourceSystem", "ExternalOperationId" }, unique: true, filter: "[ExternalOperationId] <> ''");
        migrationBuilder.CreateIndex("IX_Attachments_SourceSystem_ExternalOperationId", "Attachments", new[] { "SourceSystem", "ExternalOperationId" }, unique: true, filter: "[ExternalOperationId] <> ''");
        migrationBuilder.CreateIndex("IX_IntegrationErrors_RunId", "IntegrationErrors", "RunId");
        migrationBuilder.CreateIndex("IX_IntegrationRuns_StartedAt", "IntegrationRuns", "StartedAt");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("IntegrationErrors"); migrationBuilder.DropTable("IntegrationRuns");
        migrationBuilder.DropIndex("IX_Forecasts_SourceSystem_ExternalOperationId", "Forecasts"); migrationBuilder.DropIndex("IX_Attachments_SourceSystem_ExternalOperationId", "Attachments");
        migrationBuilder.DropColumn("ExternalOperationId", "Forecasts"); migrationBuilder.DropColumn("LastSyncedAt", "Forecasts"); migrationBuilder.DropColumn("SourceModifiedAt", "Forecasts"); migrationBuilder.DropColumn("SourceSystem", "Forecasts");
        migrationBuilder.DropColumn("ExternalOperationId", "Attachments"); migrationBuilder.DropColumn("SourceSystem", "Attachments");
    }
}
