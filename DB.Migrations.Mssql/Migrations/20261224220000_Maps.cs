using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Mssql.Migrations
{
    /// <inheritdoc />
    public partial class Maps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Maps",
                columns: table => new
                {
                    Identifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PlayerCount = table.Column<int>(type: "int", nullable: false),
                    Tiles = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Maps", x => x.Identifier);
                });

            migrationBuilder.CreateTable(
                name: "ExpansionMap",
                columns: table => new
                {
                    ExpansionsIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MapsIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpansionMap", x => new { x.ExpansionsIdentifier, x.MapsIdentifier });
                    table.ForeignKey(
                        name: "FK_ExpansionMap_Expansions_ExpansionsIdentifier",
                        column: x => x.ExpansionsIdentifier,
                        principalTable: "Expansions",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExpansionMap_Maps_MapsIdentifier",
                        column: x => x.MapsIdentifier,
                        principalTable: "Maps",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExpansionMap_MapsIdentifier",
                table: "ExpansionMap",
                column: "MapsIdentifier");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExpansionMap");

            migrationBuilder.DropTable(
                name: "Maps");
        }
    }
}
