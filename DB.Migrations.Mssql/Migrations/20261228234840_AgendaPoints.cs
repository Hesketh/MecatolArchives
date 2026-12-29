using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Mssql.Migrations
{
    /// <inheritdoc />
    public partial class AgendaPoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AgendaPoints",
                columns: table => new
                {
                    AgendaIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Moment = table.Column<int>(type: "int", nullable: false),
                    Target = table.Column<int>(type: "int", nullable: false),
                    Points = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgendaPoints", x => new { x.AgendaIdentifier, x.Moment, x.Target });
                    table.ForeignKey(
                        name: "FK_AgendaPoints_Agendas_AgendaIdentifier",
                        column: x => x.AgendaIdentifier,
                        principalTable: "Agendas",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompanionAward",
                columns: table => new
                {
                    PlayIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    PersonIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Points = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanionAward", x => new { x.PlayIdentifier, x.Number, x.PersonIdentifier });
                    table.ForeignKey(
                        name: "FK_CompanionAward_CompanionEvent_PlayIdentifier_Number",
                        columns: x => new { x.PlayIdentifier, x.Number },
                        principalTable: "CompanionEvent",
                        principalColumns: new[] { "PlayIdentifier", "Number" },
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AgendaPoints");

            migrationBuilder.DropTable(
                name: "CompanionAward");
        }
    }
}
