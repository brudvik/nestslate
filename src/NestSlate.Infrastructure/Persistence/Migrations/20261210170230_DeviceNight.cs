using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NestSlate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DeviceNight : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Night",
                table: "Devices",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "NightEndMinute",
                table: "Devices",
                type: "int",
                nullable: false,
                defaultValue: 360);

            migrationBuilder.AddColumn<int>(
                name: "NightStartMinute",
                table: "Devices",
                type: "int",
                nullable: false,
                defaultValue: 1320);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Night",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "NightEndMinute",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "NightStartMinute",
                table: "Devices");
        }
    }
}
