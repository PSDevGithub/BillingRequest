using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class JobResponsibles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Data_InvoiceResponsibleId",
                table: "MasterData",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_InvoiceResponsibleName",
                table: "MasterData",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_ManagerId",
                table: "MasterData",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_ManagerName",
                table: "MasterData",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_RegionalManagerId",
                table: "MasterData",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_RegionalManagerName",
                table: "MasterData",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_SeniorId",
                table: "MasterData",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Data_SeniorName",
                table: "MasterData",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Data_InvoiceResponsibleId",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "Data_InvoiceResponsibleName",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "Data_ManagerId",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "Data_ManagerName",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "Data_RegionalManagerId",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "Data_RegionalManagerName",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "Data_SeniorId",
                table: "MasterData");

            migrationBuilder.DropColumn(
                name: "Data_SeniorName",
                table: "MasterData");
        }
    }
}
