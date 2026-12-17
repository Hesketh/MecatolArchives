using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class UnknownPerson : Migration
    {
        // In upper case because SQLite compares identifiers as text
        private const string BuiltIn = "6BA265B8-9DB8-435D-8605-DE260D417355";
        private const string Ordinary = "6D34B531-EEB4-48D2-ACD6-5DD64763F8E3";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "People",
                columns: new[] { "Identifier", "DefaultColourIdentifier", "HideFromStatistics", "Name" },
                values: new object[] { new Guid(BuiltIn), null, true, "_Unknown_" });

            // Replaces any that were added by hand. Deleting a person also deletes their results, so those are moved first.
            const string replaced = $"SELECT Identifier FROM People WHERE Name = '_Unknown_' AND Identifier <> '{BuiltIn}'";
            migrationBuilder.Sql($"UPDATE Players SET PersonIdentifier = '{BuiltIn}' WHERE PersonIdentifier IN ({replaced})");
            migrationBuilder.Sql($"DELETE FROM People WHERE Name = '_Unknown_' AND Identifier <> '{BuiltIn}'");
        }

        /// <remarks>Leaves an ordinary person in its place, so that no results are deleted along with it</remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "People",
                columns: new[] { "Identifier", "DefaultColourIdentifier", "HideFromStatistics", "Name" },
                values: new object[] { new Guid(Ordinary), null, true, "_Unknown_" });

            migrationBuilder.Sql($"UPDATE Players SET PersonIdentifier = '{Ordinary}' WHERE PersonIdentifier = '{BuiltIn}'");

            migrationBuilder.DeleteData(
                table: "People",
                keyColumn: "Identifier",
                keyValue: new Guid(BuiltIn));
        }
    }
}
