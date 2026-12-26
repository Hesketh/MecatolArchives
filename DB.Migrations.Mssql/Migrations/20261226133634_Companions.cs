using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Mssql.Migrations
{
    /// <inheritdoc />
    public partial class Companions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Companions",
                columns: table => new
                {
                    PlayIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Link = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShownOnDraft = table.Column<bool>(type: "bit", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Companions", x => x.PlayIdentifier);
                    table.ForeignKey(
                        name: "FK_Companions_Plays_PlayIdentifier",
                        column: x => x.PlayIdentifier,
                        principalTable: "Plays",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompanionEvent",
                columns: table => new
                {
                    PlayIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    UtcTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    PersonIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Value = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<int>(type: "int", nullable: true),
                    Text = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanionEvent", x => new { x.PlayIdentifier, x.Number });
                    table.ForeignKey(
                        name: "FK_CompanionEvent_Companions_PlayIdentifier",
                        column: x => x.PlayIdentifier,
                        principalTable: "Companions",
                        principalColumn: "PlayIdentifier",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompanionSeat",
                columns: table => new
                {
                    PlayIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Seat = table.Column<int>(type: "int", nullable: false),
                    SpeakerOrder = table.Column<int>(type: "int", nullable: false),
                    PersonIdentifier = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanionSeat", x => new { x.PlayIdentifier, x.Seat });
                    table.ForeignKey(
                        name: "FK_CompanionSeat_Companions_PlayIdentifier",
                        column: x => x.PlayIdentifier,
                        principalTable: "Companions",
                        principalColumn: "PlayIdentifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CompanionSeat_People_PersonIdentifier",
                        column: x => x.PersonIdentifier,
                        principalTable: "People",
                        principalColumn: "Identifier",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Companions_Link",
                table: "Companions",
                column: "Link",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompanionSeat_PersonIdentifier",
                table: "CompanionSeat",
                column: "PersonIdentifier");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanionEvent");

            migrationBuilder.DropTable(
                name: "CompanionSeat");

            migrationBuilder.DropTable(
                name: "Companions");
        }
    }
}
