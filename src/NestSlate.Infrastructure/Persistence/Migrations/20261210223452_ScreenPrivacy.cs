using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NestSlate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ScreenPrivacy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SharedSpace",
                table: "Devices",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SharedSpace",
                table: "Devices");
        }
    }
}
