using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Hesketh.MecatolArchives.DB.Migrations.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class SplitVariants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Moves what used to be kept as variants, named like "Build - Milty" or "HR - No Support Swaps".
            // Matched by name, as the variants that came with the database may have since been renamed.
            // Nothing is removed until the games refer to what replaces it.
            const string isDraftPlan =
                "(v.Name LIKE 'Build - %' OR v.Name IN ('Competitive', 'Cooperative', 'Milty', 'Prebuilt'))";
            const string draftPlanName =
                "CASE WHEN v.Name LIKE 'Build - %' THEN SUBSTRING(v.Name, 9, 4000) ELSE v.Name END";
            const string isHouseRule =
                "(v.Name LIKE 'HR - %' OR v.Name = 'No Support Swaps')";
            const string houseRuleName =
                "CASE WHEN v.Name LIKE 'HR - %' THEN SUBSTRING(v.Name, 6, 4000) ELSE v.Name END";
            const string isExpansion = "v.Name LIKE 'HB - %'";
            const string expansionName = "SUBSTRING(v.Name, 6, 4000)";

            migrationBuilder.Sql($"""
                INSERT INTO DraftPlans (Identifier, Name)
                SELECT v.Identifier, {draftPlanName} FROM Variants v
                WHERE {isDraftPlan} AND NOT EXISTS (SELECT 1 FROM DraftPlans d WHERE d.Name = {draftPlanName})
                """);
            migrationBuilder.Sql($"""
                UPDATE Plays SET DraftPlanIdentifier = (
                    SELECT d.Identifier FROM PlayVariant pv
                    INNER JOIN Variants v ON v.Identifier = pv.VariantsIdentifier
                    INNER JOIN DraftPlans d ON d.Name = {draftPlanName}
                    WHERE pv.PlaysIdentifier = Plays.Identifier AND {isDraftPlan}
                    ORDER BY d.Name LIMIT 1)
                """);

            migrationBuilder.Sql($"""
                INSERT INTO HouseRules (Identifier, Name)
                SELECT v.Identifier, {houseRuleName} FROM Variants v
                WHERE {isHouseRule} AND NOT EXISTS (SELECT 1 FROM HouseRules h WHERE h.Name = {houseRuleName})
                """);
            migrationBuilder.Sql($"""
                INSERT INTO HouseRulePlay (HouseRulesIdentifier, PlaysIdentifier)
                SELECT DISTINCT h.Identifier, pv.PlaysIdentifier FROM PlayVariant pv
                INNER JOIN Variants v ON v.Identifier = pv.VariantsIdentifier
                INNER JOIN HouseRules h ON h.Name = {houseRuleName}
                WHERE {isHouseRule}
                """);

            // Homebrew content is an expansion, which the game may already have been given
            migrationBuilder.Sql($"""
                INSERT INTO Expansions (Identifier, Name)
                SELECT v.Identifier, {expansionName} FROM Variants v
                WHERE {isExpansion} AND NOT EXISTS (SELECT 1 FROM Expansions e WHERE e.Name = {expansionName})
                """);
            migrationBuilder.Sql($"""
                INSERT INTO ExpansionPlay (ExpansionsIdentifier, PlaysIdentifier)
                SELECT DISTINCT e.Identifier, pv.PlaysIdentifier FROM PlayVariant pv
                INNER JOIN Variants v ON v.Identifier = pv.VariantsIdentifier
                INNER JOIN Expansions e ON e.Name = {expansionName}
                WHERE {isExpansion} AND NOT EXISTS (
                    SELECT 1 FROM ExpansionPlay ep
                    WHERE ep.ExpansionsIdentifier = e.Identifier AND ep.PlaysIdentifier = pv.PlaysIdentifier)
                """);

            // How the draft was done ("Draft - Snake") is deliberately no longer recorded
            const string removed = $"""
                SELECT v.Identifier FROM Variants v
                WHERE {isDraftPlan} OR {isHouseRule} OR {isExpansion} OR v.Name LIKE 'Draft - %'
                """;
            migrationBuilder.Sql($"DELETE FROM PlayVariant WHERE VariantsIdentifier IN ({removed})");
            migrationBuilder.Sql($"DELETE FROM Variants WHERE Identifier IN ({removed})");

            // Only the type of game is left, so it does not need a prefix
            migrationBuilder.Sql("UPDATE Variants SET Name = SUBSTRING(Name, 8, 4000) WHERE Name LIKE 'Mode - %'");
        }

        /// <remarks>Only brings back the variants that came with the database, not which games used them</remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Variants",
                columns: new[] { "Identifier", "Name" },
                values: new object[,]
                {
                    { new Guid("c0db28a6-29e1-4463-a187-dd49d5416c0a"), "Milty" },
                    { new Guid("f018f38e-85fd-4c5b-9036-d9c071aae506"), "Competitive" }
                });
        }
    }
}
