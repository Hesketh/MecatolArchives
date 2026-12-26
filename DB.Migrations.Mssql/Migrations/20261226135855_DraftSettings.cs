using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Mssql.Migrations
{
    /// <inheritdoc />
    public partial class DraftSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "PointGoal",
                table: "Drafts",
                type: "bigint",
                nullable: false,
                defaultValue: 10L);

            migrationBuilder.AddColumn<double>(
                name: "RulesVersion",
                table: "Drafts",
                type: "float",
                nullable: false,
                defaultValue: 1.0);

            migrationBuilder.CreateTable(
                name: "DraftGalacticEvent",
                columns: table => new
                {
                    DraftIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GalacticEventsIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DraftGalacticEvent", x => new { x.DraftIdentifier, x.GalacticEventsIdentifier });
                    table.ForeignKey(
                        name: "FK_DraftGalacticEvent_Drafts_DraftIdentifier",
                        column: x => x.DraftIdentifier,
                        principalTable: "Drafts",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DraftGalacticEvent_GalacticEvents_GalacticEventsIdentifier",
                        column: x => x.GalacticEventsIdentifier,
                        principalTable: "GalacticEvents",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DraftHouseRule",
                columns: table => new
                {
                    DraftIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HouseRulesIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DraftHouseRule", x => new { x.DraftIdentifier, x.HouseRulesIdentifier });
                    table.ForeignKey(
                        name: "FK_DraftHouseRule_Drafts_DraftIdentifier",
                        column: x => x.DraftIdentifier,
                        principalTable: "Drafts",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DraftHouseRule_HouseRules_HouseRulesIdentifier",
                        column: x => x.HouseRulesIdentifier,
                        principalTable: "HouseRules",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DraftVariant",
                columns: table => new
                {
                    DraftIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VariantsIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DraftVariant", x => new { x.DraftIdentifier, x.VariantsIdentifier });
                    table.ForeignKey(
                        name: "FK_DraftVariant_Drafts_DraftIdentifier",
                        column: x => x.DraftIdentifier,
                        principalTable: "Drafts",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DraftVariant_Variants_VariantsIdentifier",
                        column: x => x.VariantsIdentifier,
                        principalTable: "Variants",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DraftGalacticEvent_GalacticEventsIdentifier",
                table: "DraftGalacticEvent",
                column: "GalacticEventsIdentifier");

            migrationBuilder.CreateIndex(
                name: "IX_DraftHouseRule_HouseRulesIdentifier",
                table: "DraftHouseRule",
                column: "HouseRulesIdentifier");

            migrationBuilder.CreateIndex(
                name: "IX_DraftVariant_VariantsIdentifier",
                table: "DraftVariant",
                column: "VariantsIdentifier");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DraftGalacticEvent");

            migrationBuilder.DropTable(
                name: "DraftHouseRule");

            migrationBuilder.DropTable(
                name: "DraftVariant");

            migrationBuilder.DropColumn(
                name: "PointGoal",
                table: "Drafts");

            migrationBuilder.DropColumn(
                name: "RulesVersion",
                table: "Drafts");
        }
    }
}
