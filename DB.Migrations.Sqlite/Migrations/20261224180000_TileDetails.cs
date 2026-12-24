using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class TileDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Anomalies",
                table: "Tiles",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "HasDetails",
                table: "Tiles",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HomeSystem",
                table: "Tiles",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Wormholes",
                table: "Tiles",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "TilePlanet",
                columns: table => new
                {
                    TileNumber = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Resources = table.Column<int>(type: "INTEGER", nullable: false),
                    Influence = table.Column<int>(type: "INTEGER", nullable: false),
                    Traits = table.Column<int>(type: "INTEGER", nullable: false),
                    TechSpecialties = table.Column<int>(type: "INTEGER", nullable: false),
                    Legendary = table.Column<bool>(type: "INTEGER", nullable: false),
                    SpaceStation = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TilePlanet", x => new { x.TileNumber, x.Position });
                    table.ForeignKey(
                        name: "FK_TilePlanet_Tiles_TileNumber",
                        column: x => x.TileNumber,
                        principalTable: "Tiles",
                        principalColumn: "Number",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TilePlanet");

            migrationBuilder.DropColumn(
                name: "Anomalies",
                table: "Tiles");

            migrationBuilder.DropColumn(
                name: "HasDetails",
                table: "Tiles");

            migrationBuilder.DropColumn(
                name: "HomeSystem",
                table: "Tiles");

            migrationBuilder.DropColumn(
                name: "Wormholes",
                table: "Tiles");
        }
    }
}
