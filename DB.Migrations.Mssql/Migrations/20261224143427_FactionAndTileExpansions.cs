using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Mssql.Migrations
{
    /// <inheritdoc />
    public partial class FactionAndTileExpansions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExpansionFaction",
                columns: table => new
                {
                    ExpansionsIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FactionsIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpansionFaction", x => new { x.ExpansionsIdentifier, x.FactionsIdentifier });
                    table.ForeignKey(
                        name: "FK_ExpansionFaction_Expansions_ExpansionsIdentifier",
                        column: x => x.ExpansionsIdentifier,
                        principalTable: "Expansions",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExpansionFaction_Factions_FactionsIdentifier",
                        column: x => x.FactionsIdentifier,
                        principalTable: "Factions",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExpansionTile",
                columns: table => new
                {
                    ExpansionsIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TilesNumber = table.Column<string>(type: "nvarchar(32)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpansionTile", x => new { x.ExpansionsIdentifier, x.TilesNumber });
                    table.ForeignKey(
                        name: "FK_ExpansionTile_Expansions_ExpansionsIdentifier",
                        column: x => x.ExpansionsIdentifier,
                        principalTable: "Expansions",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExpansionTile_Tiles_TilesNumber",
                        column: x => x.TilesNumber,
                        principalTable: "Tiles",
                        principalColumn: "Number",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Expansions",
                columns: new[] { "Identifier", "Name" },
                values: new object[] { new Guid("a7d3f0b2-4c19-4e6a-9b58-1f2e8c6d5a40"), "Thunder's Edge" });

            migrationBuilder.CreateIndex(
                name: "IX_ExpansionFaction_FactionsIdentifier",
                table: "ExpansionFaction",
                column: "FactionsIdentifier");

            migrationBuilder.CreateIndex(
                name: "IX_ExpansionTile_TilesNumber",
                table: "ExpansionTile",
                column: "TilesNumber");

            AddFactionExpansions(migrationBuilder);
        }

        // In upper case because SQLite compares identifiers as text
        private const string ProphecyOfKings = "FB08D4E6-5AC1-4CBF-8EB9-166F6C5E41F0";
        private const string CodexVigil = "1EB732BA-74AC-4993-943E-CD6F3650D310";
        private const string ThundersEdge = "A7D3F0B2-4C19-4E6A-9B58-1F2E8C6D5A40";
        private const string OrdinaryThundersEdge = "C3E91B57-8A24-4F0D-B6C9-7D15A2F4E8B3";

        /// <summary>
        /// Gives the factions that came with the database their expansions, where both are still there
        /// </summary>
        private static void AddFactionExpansions(MigrationBuilder migrationBuilder)
        {
            // Replaces any that were added by hand, keeping the games that used them
            const string replaced = $"""
                SELECT Identifier FROM Expansions
                WHERE Name IN ('Thunder''s Edge', 'Thunders Edge') AND Identifier <> '{ThundersEdge}'
                """;
            migrationBuilder.Sql($"""
                INSERT INTO ExpansionPlay (ExpansionsIdentifier, PlaysIdentifier)
                SELECT DISTINCT '{ThundersEdge}', PlaysIdentifier FROM ExpansionPlay
                WHERE ExpansionsIdentifier IN ({replaced})
                """);
            // Removes them from those games too
            migrationBuilder.Sql($"DELETE FROM Expansions WHERE Identifier IN ({replaced})");

            const string prophecyFactions = """
                'BE81D0FD-0BA8-4D55-AC65-4EB66D49028A', 'F39815C4-B651-4ED4-86E0-5B4F5F6128EF',
                '2FFFA08D-40AB-4E29-8E4A-0CDA97B664BE', '26251032-94C9-4331-8CCF-697755213FAD',
                '4210C2BB-F773-4721-907B-1C3E1CD11357', 'C4E77F65-5A61-404F-8793-B672CCDB29A4',
                '91DA5E70-A3DB-4168-B18D-61AE7B899B48'
                """;
            // The three kinds of Council Keleres
            const string keleresFactions = """
                '51EE1C82-279B-444C-A6AA-A8CD475612FD', 'D819ECF0-3CCD-45D1-9F19-BA045D39FD65',
                '0747201A-F0AE-4C88-840F-00A3D6C618A0'
                """;

            Link(ProphecyOfKings, prophecyFactions);
            Link(CodexVigil, keleresFactions);
            Link(ThundersEdge, keleresFactions);

            void Link(string expansion, string factions)
            {
                migrationBuilder.Sql($"""
                    INSERT INTO ExpansionFaction (ExpansionsIdentifier, FactionsIdentifier)
                    SELECT e.Identifier, f.Identifier FROM Expansions e CROSS JOIN Factions f
                    WHERE e.Identifier = '{expansion}' AND f.Identifier IN ({factions})
                    """);
            }
        }

        /// <remarks>Games keep an ordinary Thunder's Edge expansion, so that nothing about them is lost</remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            const string used = $"SELECT 1 FROM ExpansionPlay WHERE ExpansionsIdentifier = '{ThundersEdge}'";
            migrationBuilder.Sql($"""
                INSERT INTO Expansions (Identifier, Name)
                SELECT '{OrdinaryThundersEdge}', Name FROM Expansions
                WHERE Identifier = '{ThundersEdge}' AND EXISTS ({used})
                """);
            migrationBuilder.Sql($"""
                UPDATE ExpansionPlay SET ExpansionsIdentifier = '{OrdinaryThundersEdge}'
                WHERE ExpansionsIdentifier = '{ThundersEdge}'
                """);

            migrationBuilder.DropTable(
                name: "ExpansionFaction");

            migrationBuilder.DropTable(
                name: "ExpansionTile");

            migrationBuilder.DeleteData(
                table: "Expansions",
                keyColumn: "Identifier",
                keyValue: new Guid("a7d3f0b2-4c19-4e6a-9b58-1f2e8c6d5a40"));
        }
    }
}
