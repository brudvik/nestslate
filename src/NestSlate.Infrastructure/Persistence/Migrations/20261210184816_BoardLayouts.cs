using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NestSlate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BoardLayouts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing boards have no other layouts. MySQL allows a JSON default only as an expression.
            migrationBuilder.Sql("ALTER TABLE `Dashboards` ADD `Layouts` json NOT NULL DEFAULT (JSON_ARRAY());");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Layouts",
                table: "Dashboards");
        }
    }
}
