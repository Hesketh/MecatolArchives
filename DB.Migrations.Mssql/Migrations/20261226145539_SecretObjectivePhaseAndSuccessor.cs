using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Mssql.Migrations
{
    /// <inheritdoc />
    public partial class SecretObjectivePhaseAndSuccessor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Phase",
                table: "SecretObjectives",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "SucceededByIdentifier",
                table: "SecretObjectives",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SecretObjectives_SucceededByIdentifier",
                table: "SecretObjectives",
                column: "SucceededByIdentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_SecretObjectives_SecretObjectives_SucceededByIdentifier",
                table: "SecretObjectives",
                column: "SucceededByIdentifier",
                principalTable: "SecretObjectives",
                principalColumn: "Identifier",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SecretObjectives_SecretObjectives_SucceededByIdentifier",
                table: "SecretObjectives");

            migrationBuilder.DropIndex(
                name: "IX_SecretObjectives_SucceededByIdentifier",
                table: "SecretObjectives");

            migrationBuilder.DropColumn(
                name: "Phase",
                table: "SecretObjectives");

            migrationBuilder.DropColumn(
                name: "SucceededByIdentifier",
                table: "SecretObjectives");
        }
    }
}
