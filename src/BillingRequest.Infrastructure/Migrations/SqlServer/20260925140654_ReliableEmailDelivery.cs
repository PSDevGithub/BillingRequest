using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class ReliableEmailDelivery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DispatchMessages_InvoiceId",
                table: "DispatchMessages");

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                table: "DispatchMessages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE [DispatchMessages] SET [IdempotencyKey] = N'legacy:' + replace(convert(nvarchar(36), [Id]), N'-', N'')");

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "DispatchMessages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastAttemptAt",
                table: "DispatchMessages",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LeaseOwner",
                table: "DispatchMessages",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LeaseUntil",
                table: "DispatchMessages",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextAttemptAt",
                table: "DispatchMessages",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProviderMessageId",
                table: "DispatchMessages",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DispatchMessages_IdempotencyKey",
                table: "DispatchMessages");

            migrationBuilder.DropIndex(
                name: "IX_DispatchMessages_InvoiceId",
                table: "DispatchMessages");

            migrationBuilder.DropIndex(
                name: "IX_DispatchMessages_State_NextAttemptAt_LeaseUntil",
                table: "DispatchMessages");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "DispatchMessages");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "DispatchMessages");

            migrationBuilder.DropColumn(
                name: "LastAttemptAt",
                table: "DispatchMessages");

            migrationBuilder.DropColumn(
                name: "LeaseOwner",
                table: "DispatchMessages");

            migrationBuilder.DropColumn(
                name: "LeaseUntil",
                table: "DispatchMessages");

            migrationBuilder.DropColumn(
                name: "NextAttemptAt",
                table: "DispatchMessages");

            migrationBuilder.DropColumn(
                name: "ProviderMessageId",
                table: "DispatchMessages");

            migrationBuilder.CreateIndex(
                name: "IX_DispatchMessages_InvoiceId",
                table: "DispatchMessages",
                column: "InvoiceId",
                unique: true);
        }
    }
}
