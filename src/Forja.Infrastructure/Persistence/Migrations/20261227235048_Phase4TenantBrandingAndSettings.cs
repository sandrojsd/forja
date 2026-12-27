using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Forja.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase4TenantBrandingAndSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PrimaryColor",
                table: "tenants",
                newName: "AccentColor");

            migrationBuilder.AddColumn<string>(
                name: "BrandName",
                table: "tenants",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "DefaultMonthlyFee",
                table: "tenants",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                table: "tenants",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            // Tenants existentes passam a usar o próprio nome como marca.
            migrationBuilder.Sql("UPDATE tenants SET \"BrandName\" = \"Name\" WHERE \"BrandName\" = '';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BrandName",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "DefaultMonthlyFee",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                table: "tenants");

            migrationBuilder.RenameColumn(
                name: "AccentColor",
                table: "tenants",
                newName: "PrimaryColor");
        }
    }
}
