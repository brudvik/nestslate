using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NestSlate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PowerRates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "NorgesprisNok",
                table: "SourceSettings",
                type: "decimal(8,4)",
                precision: 8,
                scale: 4,
                nullable: false,
                defaultValue: 0.40m);

            migrationBuilder.AddColumn<int>(
                name: "SupportPercent",
                table: "SourceSettings",
                type: "int",
                nullable: false,
                defaultValue: 90);

            migrationBuilder.AddColumn<decimal>(
                name: "SupportThresholdNok",
                table: "SourceSettings",
                type: "decimal(8,4)",
                precision: 8,
                scale: 4,
                nullable: false,
                defaultValue: 0.77m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NorgesprisNok",
                table: "SourceSettings");

            migrationBuilder.DropColumn(
                name: "SupportPercent",
                table: "SourceSettings");

            migrationBuilder.DropColumn(
                name: "SupportThresholdNok",
                table: "SourceSettings");
        }
    }
}
