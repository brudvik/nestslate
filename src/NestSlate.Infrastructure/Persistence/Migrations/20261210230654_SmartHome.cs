using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NestSlate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SmartHome : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowControl",
                table: "Devices",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "SmartHomeConnections",
                columns: table => new
                {
                    Id = table.Column<byte[]>(type: "binary(16)", nullable: false),
                    FamilyId = table.Column<byte[]>(type: "binary(16)", nullable: false),
                    Provider = table.Column<int>(type: "int", nullable: false),
                    BaseUrl = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    TokenProtected = table.Column<string>(type: "varchar(4000)", maxLength: 4000, nullable: false),
                    UpdatedBy = table.Column<byte[]>(type: "binary(16)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmartHomeConnections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SmartHomeConnections_Families_FamilyId",
                        column: x => x.FamilyId,
                        principalTable: "Families",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_SmartHomeConnections_FamilyId_Provider",
                table: "SmartHomeConnections",
                columns: new[] { "FamilyId", "Provider" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SmartHomeConnections");

            migrationBuilder.DropColumn(
                name: "AllowControl",
                table: "Devices");
        }
    }
}
