using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class CompanionControlLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ControlLink",
                table: "Companions",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Each game that is already there needs one of its own, which nobody can guess
            migrationBuilder.Sql("UPDATE Companions SET ControlLink = upper(hex(randomblob(4)) || '-' || hex(randomblob(2)) || '-' || hex(randomblob(2)) || '-' || hex(randomblob(2)) || '-' || hex(randomblob(6)))");

            migrationBuilder.CreateIndex(
                name: "IX_Companions_ControlLink",
                table: "Companions",
                column: "ControlLink",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Companions_ControlLink",
                table: "Companions");

            migrationBuilder.DropColumn(
                name: "ControlLink",
                table: "Companions");
        }
    }
}
