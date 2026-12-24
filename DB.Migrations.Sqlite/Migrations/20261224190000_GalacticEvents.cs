using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class GalacticEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GalacticEvents",
                columns: table => new
                {
                    Identifier = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    ExpansionIdentifier = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GalacticEvents", x => x.Identifier);
                    table.ForeignKey(
                        name: "FK_GalacticEvents_Expansions_ExpansionIdentifier",
                        column: x => x.ExpansionIdentifier,
                        principalTable: "Expansions",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GalacticEventPlay",
                columns: table => new
                {
                    GalacticEventsIdentifier = table.Column<Guid>(type: "TEXT", nullable: false),
                    PlaysIdentifier = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GalacticEventPlay", x => new { x.GalacticEventsIdentifier, x.PlaysIdentifier });
                    table.ForeignKey(
                        name: "FK_GalacticEventPlay_GalacticEvents_GalacticEventsIdentifier",
                        column: x => x.GalacticEventsIdentifier,
                        principalTable: "GalacticEvents",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GalacticEventPlay_Plays_PlaysIdentifier",
                        column: x => x.PlaysIdentifier,
                        principalTable: "Plays",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GalacticEventPlay_PlaysIdentifier",
                table: "GalacticEventPlay",
                column: "PlaysIdentifier");

            migrationBuilder.CreateIndex(
                name: "IX_GalacticEvents_ExpansionIdentifier",
                table: "GalacticEvents",
                column: "ExpansionIdentifier");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GalacticEventPlay");

            migrationBuilder.DropTable(
                name: "GalacticEvents");
        }
    }
}
