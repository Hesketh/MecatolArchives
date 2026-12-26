using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Mssql.Migrations
{
    /// <inheritdoc />
    public partial class Drafts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Drafts",
                columns: table => new
                {
                    Identifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UtcCreated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Map = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Slices = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    PlayIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Drafts", x => x.Identifier);
                    table.ForeignKey(
                        name: "FK_Drafts_Plays_PlayIdentifier",
                        column: x => x.PlayIdentifier,
                        principalTable: "Plays",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "DraftExpansion",
                columns: table => new
                {
                    DraftIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpansionsIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DraftExpansion", x => new { x.DraftIdentifier, x.ExpansionsIdentifier });
                    table.ForeignKey(
                        name: "FK_DraftExpansion_Drafts_DraftIdentifier",
                        column: x => x.DraftIdentifier,
                        principalTable: "Drafts",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DraftExpansion_Expansions_ExpansionsIdentifier",
                        column: x => x.ExpansionsIdentifier,
                        principalTable: "Expansions",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DraftFaction",
                columns: table => new
                {
                    DraftIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FactionsIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DraftFaction", x => new { x.DraftIdentifier, x.FactionsIdentifier });
                    table.ForeignKey(
                        name: "FK_DraftFaction_Drafts_DraftIdentifier",
                        column: x => x.DraftIdentifier,
                        principalTable: "Drafts",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DraftFaction_Factions_FactionsIdentifier",
                        column: x => x.FactionsIdentifier,
                        principalTable: "Factions",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DraftPick",
                columns: table => new
                {
                    DraftIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<int>(type: "int", nullable: false),
                    FactionIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DraftPick", x => new { x.DraftIdentifier, x.Number });
                    table.ForeignKey(
                        name: "FK_DraftPick_Drafts_DraftIdentifier",
                        column: x => x.DraftIdentifier,
                        principalTable: "Drafts",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DraftPick_Factions_FactionIdentifier",
                        column: x => x.FactionIdentifier,
                        principalTable: "Factions",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DraftPlayer",
                columns: table => new
                {
                    DraftIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    PersonIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DraftPlayer", x => new { x.DraftIdentifier, x.Order });
                    table.ForeignKey(
                        name: "FK_DraftPlayer_Drafts_DraftIdentifier",
                        column: x => x.DraftIdentifier,
                        principalTable: "Drafts",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DraftPlayer_People_PersonIdentifier",
                        column: x => x.PersonIdentifier,
                        principalTable: "People",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DraftExpansion_ExpansionsIdentifier",
                table: "DraftExpansion",
                column: "ExpansionsIdentifier");

            migrationBuilder.CreateIndex(
                name: "IX_DraftFaction_FactionsIdentifier",
                table: "DraftFaction",
                column: "FactionsIdentifier");

            migrationBuilder.CreateIndex(
                name: "IX_DraftPick_FactionIdentifier",
                table: "DraftPick",
                column: "FactionIdentifier");

            migrationBuilder.CreateIndex(
                name: "IX_DraftPlayer_PersonIdentifier",
                table: "DraftPlayer",
                column: "PersonIdentifier");

            migrationBuilder.CreateIndex(
                name: "IX_Drafts_PlayIdentifier",
                table: "Drafts",
                column: "PlayIdentifier");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DraftExpansion");

            migrationBuilder.DropTable(
                name: "DraftFaction");

            migrationBuilder.DropTable(
                name: "DraftPick");

            migrationBuilder.DropTable(
                name: "DraftPlayer");

            migrationBuilder.DropTable(
                name: "Drafts");
        }
    }
}
