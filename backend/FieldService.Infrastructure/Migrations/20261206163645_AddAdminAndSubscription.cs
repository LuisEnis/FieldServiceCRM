using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FieldService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminAndSubscription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPlatform",
                table: "Companies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubscriptionEndsAtUtc",
                table: "Companies",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Companies_IsPlatform",
                table: "Companies",
                column: "IsPlatform",
                unique: true,
                filter: "[IsPlatform] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Companies_IsPlatform",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "IsPlatform",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "SubscriptionEndsAtUtc",
                table: "Companies");
        }
    }
}
