using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NestSlate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FamilyPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FamilyPhotos",
                columns: table => new
                {
                    Id = table.Column<byte[]>(type: "binary(16)", nullable: false),
                    FamilyId = table.Column<byte[]>(type: "binary(16)", nullable: false),
                    UploadedBy = table.Column<byte[]>(type: "binary(16)", nullable: false),
                    UploadedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Width = table.Column<int>(type: "int", nullable: false),
                    Height = table.Column<int>(type: "int", nullable: false),
                    Bytes = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FamilyPhotos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FamilyPhotos_Families_FamilyId",
                        column: x => x.FamilyId,
                        principalTable: "Families",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_FamilyPhotos_FamilyId_UploadedAtUtc",
                table: "FamilyPhotos",
                columns: new[] { "FamilyId", "UploadedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FamilyPhotos");
        }
    }
}
