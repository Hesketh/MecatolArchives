using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hesketh.MecatolArchives.DB.Migrations.Mssql.Migrations
{
    /// <inheritdoc />
    public partial class FactionHomeTile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HomeTile",
                table: "Factions",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("0747201a-f0ae-4c88-840f-00a3d6c618a0"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("0cc14756-19f7-42ef-acd0-156fab6bcd2b"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("11ee6931-58d5-4808-b2c5-e3d4b7bf4343"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("1a5777dc-4106-46ec-8168-596c7c9edd36"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("2002e0b3-603f-4b66-8268-2ca8ab2bfce4"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("26251032-94c9-4331-8ccf-697755213fad"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("279eefc5-4bd3-41be-93d0-b49bd6e9b7d6"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("2c637584-cdbb-485e-8c3f-bc713eebaa03"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("2e017142-848a-4203-a109-1fa905a5db04"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("2fffa08d-40ab-4e29-8e4a-0cda97b664be"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("4210c2bb-f773-4721-907b-1c3e1cd11357"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("4df36a67-6b3d-4966-ae0c-6ebdb6d0a97d"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("51ee1c82-279b-444c-a6aa-a8cd475612fd"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("5265b1f2-4422-4d0b-8711-582330d9afe4"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("609382d1-c969-4144-916a-ad4c13df1352"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("79c4217c-dc20-46fe-9e0b-44e852dfc64b"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("91da5e70-a3db-4168-b18d-61ae7b899b48"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("9b8cf62c-9c94-49aa-b55b-11a8f4f9a7c9"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("a386b3e8-683b-4e7e-9fba-3361bdbbeef1"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("b01aaa66-1888-4926-803e-95a864057219"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("be81d0fd-0ba8-4d55-ac65-4eb66d49028a"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("c4e77f65-5a61-404f-8793-b672ccdb29a4"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("c765da52-404b-4073-8c0c-003537169b4c"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("c9a5311a-4798-44c5-8b97-3a5bc4eaa01a"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("d819ecf0-3ccd-45d1-9f19-ba045d39fd65"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("e4d8ad5c-cf62-4001-9b81-f2a31bd87b0d"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("f39815c4-b651-4ed4-86e0-5b4f5f6128ef"),
                column: "HomeTile",
                value: null);

            migrationBuilder.UpdateData(
                table: "Factions",
                keyColumn: "Identifier",
                keyValue: new Guid("fcae96dd-793a-4393-9f5f-f378ff167b12"),
                column: "HomeTile",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HomeTile",
                table: "Factions");
        }
    }
}
