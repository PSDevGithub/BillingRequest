using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.Sqlite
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
                type: "TEXT",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE \"DispatchMessages\" SET \"IdempotencyKey\" = 'legacy:' || replace(\"Id\", '-', '')");

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "DispatchMessages",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastAttemptAt",
                table: "DispatchMessages",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LeaseOwner",
                table: "DispatchMessages",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LeaseUntil",
                table: "DispatchMessages",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextAttemptAt",
                table: "DispatchMessages",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProviderMessageId",
                table: "DispatchMessages",
                type: "TEXT",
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
