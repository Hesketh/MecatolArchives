using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Mssql.Migrations
{
    /// <inheritdoc />
    public partial class GalacticEventExpansions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExpansionGalacticEvent",
                columns: table => new
                {
                    ExpansionsIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GalacticEventsIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpansionGalacticEvent", x => new { x.ExpansionsIdentifier, x.GalacticEventsIdentifier });
                    table.ForeignKey(
                        name: "FK_ExpansionGalacticEvent_Expansions_ExpansionsIdentifier",
                        column: x => x.ExpansionsIdentifier,
                        principalTable: "Expansions",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExpansionGalacticEvent_GalacticEvents_GalacticEventsIdentifier",
                        column: x => x.GalacticEventsIdentifier,
                        principalTable: "GalacticEvents",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExpansionGalacticEvent_GalacticEventsIdentifier",
                table: "ExpansionGalacticEvent",
                column: "GalacticEventsIdentifier");

            // Each event keeps the expansion that it had
            migrationBuilder.Sql(
                """
                INSERT INTO [ExpansionGalacticEvent] ([ExpansionsIdentifier], [GalacticEventsIdentifier])
                SELECT [ExpansionIdentifier], [Identifier] FROM [GalacticEvents];
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_GalacticEvents_Expansions_ExpansionIdentifier",
                table: "GalacticEvents");

            migrationBuilder.DropIndex(
                name: "IX_GalacticEvents_ExpansionIdentifier",
                table: "GalacticEvents");

            migrationBuilder.DropColumn(
                name: "ExpansionIdentifier",
                table: "GalacticEvents");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ExpansionIdentifier",
                table: "GalacticEvents",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.Sql(
                """
                UPDATE [GalacticEvents] SET [ExpansionIdentifier] =
                    (SELECT TOP 1 [ExpansionsIdentifier] FROM [ExpansionGalacticEvent]
                     WHERE [GalacticEventsIdentifier] = [GalacticEvents].[Identifier]);
                """);

            migrationBuilder.DropTable(
                name: "ExpansionGalacticEvent");

            migrationBuilder.CreateIndex(
                name: "IX_GalacticEvents_ExpansionIdentifier",
                table: "GalacticEvents",
                column: "ExpansionIdentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_GalacticEvents_Expansions_ExpansionIdentifier",
                table: "GalacticEvents",
                column: "ExpansionIdentifier",
                principalTable: "Expansions",
                principalColumn: "Identifier",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
