using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class ReferenceDataSynchronization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastSyncedAt",
                table: "MasterData",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceHash",
                table: "MasterData",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SourceModifiedAt",
                table: "MasterData",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceSystem",
                table: "MasterData",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastSyncedAt",
                table: "ExchangeRates",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceSystem",
                table: "ExchangeRates",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Manual");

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

            migrationBuilder.CreateIndex(
                name: "IX_ReferenceSyncErrors_RunId",
                table: "ReferenceSyncErrors",
                column: "RunId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferenceSyncRuns_StartedAt",
                table: "ReferenceSyncRuns",
                column: "StartedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReferenceSyncErrors");

            migrationBuilder.DropTable(
                name: "ReferenceSyncRuns");

            migrationBuilder.DropColumn(
                name: "LastSyncedAt",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "SourceHash",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "SourceModifiedAt",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "SourceSystem",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "LastSyncedAt",
                table: "ExchangeRates");

            migrationBuilder.DropColumn(
                name: "SourceSystem",
                table: "ExchangeRates");
        }
    }
}
