using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NestSlate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TaskStars : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StarAwards",
                columns: table => new
                {
                    Id = table.Column<byte[]>(type: "binary(16)", nullable: false),
                    FamilyId = table.Column<byte[]>(type: "binary(16)", nullable: false),
                    MemberId = table.Column<byte[]>(type: "binary(16)", nullable: false),
                    ItemId = table.Column<byte[]>(type: "binary(16)", nullable: false),
                    AwardedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StarAwards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StarAwards_Families_FamilyId",
                        column: x => x.FamilyId,
                        principalTable: "Families",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_StarAwards_FamilyId_AwardedAtUtc",
                table: "StarAwards",
                columns: new[] { "FamilyId", "AwardedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StarAwards_ItemId",
                table: "StarAwards",
                column: "ItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StarAwards");
        }
    }
}
