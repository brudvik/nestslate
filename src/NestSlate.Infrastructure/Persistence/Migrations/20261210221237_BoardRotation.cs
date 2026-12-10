using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NestSlate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BoardRotation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing displays get an empty rotation; MySQL needs an expression default for json.
            migrationBuilder.Sql("ALTER TABLE `Devices` ADD `Rotation` json NOT NULL DEFAULT (JSON_ARRAY());");

            migrationBuilder.AddColumn<int>(
                name: "RotationSeconds",
                table: "Devices",
                type: "int",
                nullable: false,
                defaultValue: 60);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Rotation",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "RotationSeconds",
                table: "Devices");
        }
    }
}
