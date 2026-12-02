using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupProject.Migrations
{
    /// <inheritdoc />
    public partial class UpdateRequestItemCascadeDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Requests_Items_ItemID",
                table: "Requests");

            migrationBuilder.AddColumn<int>(
                name: "ItemID1",
                table: "Requests",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Requests_ItemID1",
                table: "Requests",
                column: "ItemID1");

            migrationBuilder.AddForeignKey(
                name: "FK_Requests_Items_ItemID",
                table: "Requests",
                column: "ItemID",
                principalTable: "Items",
                principalColumn: "ItemID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Requests_Items_ItemID1",
                table: "Requests",
                column: "ItemID1",
                principalTable: "Items",
                principalColumn: "ItemID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Requests_Items_ItemID",
                table: "Requests");

            migrationBuilder.DropForeignKey(
                name: "FK_Requests_Items_ItemID1",
                table: "Requests");

            migrationBuilder.DropIndex(
                name: "IX_Requests_ItemID1",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "ItemID1",
                table: "Requests");

            migrationBuilder.AddForeignKey(
                name: "FK_Requests_Items_ItemID",
                table: "Requests",
                column: "ItemID",
                principalTable: "Items",
                principalColumn: "ItemID");
        }
    }
}
