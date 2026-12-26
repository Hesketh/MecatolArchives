using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Mssql.Migrations
{
    /// <inheritdoc />
    public partial class TileHyperlanes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Hyperlanes",
                table: "Tiles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            // Tiles that are already there are given what the hyperlanes of the game join, as new ones are when added
            foreach (var (numbers, connections) in new[]
                     {
                         ("'83A'", "1-4"), ("'83B', '85B', '88B'", "0-2,0-3,3-5"), ("'84A'", "2-5"),
                         ("'84B', '86B', '91A'", "0-3,0-4,1-3"), ("'85A', '86A'", "1-5"), ("'87A'", "0-2,2-4,2-5"),
                         ("'87B', '91B'", "0-2,0-3"), ("'88A'", "0-4,1-4,2-4"), ("'89A'", "0-2,0-4,2-4"),
                         ("'89B', '90B'", "0-3,0-4"), ("'90A'", "1-5,2-4")
                     })
                migrationBuilder.Sql(
                    $"UPDATE Tiles SET Hyperlanes = '{connections}', HasDetails = 1 WHERE Number IN ({numbers})");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Hyperlanes",
                table: "Tiles");
        }
    }
}
