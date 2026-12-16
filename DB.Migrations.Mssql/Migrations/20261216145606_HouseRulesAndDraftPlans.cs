using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Hesketh.MecatolArchives.DB.Migrations.Mssql.Migrations
{
    /// <inheritdoc />
    public partial class HouseRulesAndDraftPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DraftPlanIdentifier",
                table: "Plays",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DraftPlans",
                columns: table => new
                {
                    Identifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DraftPlans", x => x.Identifier);
                });

            migrationBuilder.CreateTable(
                name: "HouseRules",
                columns: table => new
                {
                    Identifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HouseRules", x => x.Identifier);
                });

            migrationBuilder.CreateTable(
                name: "HouseRulePlay",
                columns: table => new
                {
                    HouseRulesIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlaysIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HouseRulePlay", x => new { x.HouseRulesIdentifier, x.PlaysIdentifier });
                    table.ForeignKey(
                        name: "FK_HouseRulePlay_HouseRules_HouseRulesIdentifier",
                        column: x => x.HouseRulesIdentifier,
                        principalTable: "HouseRules",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HouseRulePlay_Plays_PlaysIdentifier",
                        column: x => x.PlaysIdentifier,
                        principalTable: "Plays",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "DraftPlans",
                columns: new[] { "Identifier", "Name" },
                values: new object[,]
                {
                    { new Guid("3b8e2a70-51cd-4f96-9a1d-c7e04f6b2d18"), "Competitive" },
                    { new Guid("71fa3c86-d95b-4e02-a4c8-0b6d82e517f9"), "Milty" },
                    { new Guid("c25b7e49-83a0-4716-9fde-14a9360cb85d"), "Prebuilt" },
                    { new Guid("e64d19b5-0c2f-4d83-b7a6-58f13c9e7042"), "Cooperative" }
                });

            migrationBuilder.InsertData(
                table: "HouseRules",
                columns: new[] { "Identifier", "Name" },
                values: new object[] { new Guid("9d0f5c1e-6a47-4b0b-8e53-2f7c1d94ab36"), "No Support Swaps" });

            migrationBuilder.CreateIndex(
                name: "IX_Plays_DraftPlanIdentifier",
                table: "Plays",
                column: "DraftPlanIdentifier");

            migrationBuilder.CreateIndex(
                name: "IX_HouseRulePlay_PlaysIdentifier",
                table: "HouseRulePlay",
                column: "PlaysIdentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_Plays_DraftPlans_DraftPlanIdentifier",
                table: "Plays",
                column: "DraftPlanIdentifier",
                principalTable: "DraftPlans",
                principalColumn: "Identifier");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Plays_DraftPlans_DraftPlanIdentifier",
                table: "Plays");

            migrationBuilder.DropTable(
                name: "DraftPlans");

            migrationBuilder.DropTable(
                name: "HouseRulePlay");

            migrationBuilder.DropTable(
                name: "HouseRules");

            migrationBuilder.DropIndex(
                name: "IX_Plays_DraftPlanIdentifier",
                table: "Plays");

            migrationBuilder.DropColumn(
                name: "DraftPlanIdentifier",
                table: "Plays");
        }
    }
}
