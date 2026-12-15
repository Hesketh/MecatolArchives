using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AchievementTypo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Achievements",
                keyColumn: "Identifier",
                keyValue: new Guid("94a53e84-ad95-47c0-92c1-a69a0c3c60d0"),
                column: "Condition",
                value: "Refresh no other player's commodities when resolving the primary ability of the Trade strategy card");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Achievements",
                keyColumn: "Identifier",
                keyValue: new Guid("94a53e84-ad95-47c0-92c1-a69a0c3c60d0"),
                column: "Condition",
                value: "Refresh no toehr player's commodities when resolving the primary ability of the Trade strategy card");
        }
    }
}
