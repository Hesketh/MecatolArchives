using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class Agendas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Agendas",
                columns: table => new
                {
                    Identifier = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    Choice = table.Column<int>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    ForEffect = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    AgainstEffect = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    ExpansionIdentifier = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Agendas", x => x.Identifier);
                    table.ForeignKey(
                        name: "FK_Agendas_Expansions_ExpansionIdentifier",
                        column: x => x.ExpansionIdentifier,
                        principalTable: "Expansions",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AgendaRemovals",
                columns: table => new
                {
                    AgendaIdentifier = table.Column<Guid>(type: "TEXT", nullable: false),
                    RemovedByIdentifier = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgendaRemovals", x => new { x.AgendaIdentifier, x.RemovedByIdentifier });
                    table.ForeignKey(
                        name: "FK_AgendaRemovals_Agendas_AgendaIdentifier",
                        column: x => x.AgendaIdentifier,
                        principalTable: "Agendas",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AgendaRemovals_Expansions_RemovedByIdentifier",
                        column: x => x.RemovedByIdentifier,
                        principalTable: "Expansions",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AgendaRemovals_RemovedByIdentifier",
                table: "AgendaRemovals",
                column: "RemovedByIdentifier");

            migrationBuilder.CreateIndex(
                name: "IX_Agendas_ExpansionIdentifier",
                table: "Agendas",
                column: "ExpansionIdentifier");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AgendaRemovals");

            migrationBuilder.DropTable(
                name: "Agendas");
        }
    }
}
