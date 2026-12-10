using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NestSlate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DeviceTokenRotation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "PendingTokenHash",
                table: "Devices",
                type: "binary(32)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TokenIssuedAtUtc",
                table: "Devices",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            // Existing screens got their token when they were paired.
            migrationBuilder.Sql("UPDATE `Devices` SET `TokenIssuedAtUtc` = `PairedAtUtc`;");

            migrationBuilder.CreateIndex(
                name: "IX_Devices_PendingTokenHash",
                table: "Devices",
                column: "PendingTokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Devices_PendingTokenHash",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "PendingTokenHash",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "TokenIssuedAtUtc",
                table: "Devices");
        }
    }
}
