using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillingRequest.Infrastructure.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class LegacyIntIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "InvoiceIdentity");
            migrationBuilder.DropTable(name: "RuleIdentity");
            CreateIdentityTables(migrationBuilder, "int");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "InvoiceIdentity");
            migrationBuilder.DropTable(name: "RuleIdentity");
            CreateIdentityTables(migrationBuilder, "bigint");
        }

        private static void CreateIdentityTables(MigrationBuilder migrationBuilder, string sqlType)
        {
            migrationBuilder.CreateTable(
                name: "InvoiceIdentity",
                columns: table => new
                {
                    Number = table.Column<long>(type: sqlType, nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceIdentity", x => x.Number);
                    table.ForeignKey("FK_InvoiceIdentity_Invoices_InvoiceId", x => x.InvoiceId, "Invoices", "Id", onDelete: ReferentialAction.Restrict);
                });
            migrationBuilder.CreateIndex(name: "IX_InvoiceIdentity_InvoiceId", table: "InvoiceIdentity", column: "InvoiceId", unique: true);

            migrationBuilder.CreateTable(
                name: "RuleIdentity",
                columns: table => new
                {
                    Number = table.Column<long>(type: sqlType, nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleIdentity", x => x.Number);
                    table.ForeignKey("FK_RuleIdentity_Rules_RuleId", x => x.RuleId, "Rules", "Id", onDelete: ReferentialAction.Restrict);
                });
            migrationBuilder.CreateIndex(name: "IX_RuleIdentity_RuleId", table: "RuleIdentity", column: "RuleId", unique: true);
        }
    }
}
