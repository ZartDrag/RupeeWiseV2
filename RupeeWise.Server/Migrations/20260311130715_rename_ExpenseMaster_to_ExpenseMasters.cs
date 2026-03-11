using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RupeeWise.Server.Migrations
{
    /// <inheritdoc />
    public partial class rename_ExpenseMaster_to_ExpenseMasters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ExpenseMaster_ExpenseGroupMasters_ExpenseGroupId",
                table: "ExpenseMaster");

            migrationBuilder.DropForeignKey(
                name: "FK_ExpenseMaster_PaymentMasters_PaymentId",
                table: "ExpenseMaster");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ExpenseMaster",
                table: "ExpenseMaster");

            migrationBuilder.RenameTable(
                name: "ExpenseMaster",
                newName: "ExpenseMasters");

            migrationBuilder.RenameIndex(
                name: "IX_ExpenseMaster_PaymentId",
                table: "ExpenseMasters",
                newName: "IX_ExpenseMasters_PaymentId");

            migrationBuilder.RenameIndex(
                name: "IX_ExpenseMaster_ExpenseGroupId",
                table: "ExpenseMasters",
                newName: "IX_ExpenseMasters_ExpenseGroupId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ExpenseMasters",
                table: "ExpenseMasters",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ExpenseMasters_ExpenseGroupMasters_ExpenseGroupId",
                table: "ExpenseMasters",
                column: "ExpenseGroupId",
                principalTable: "ExpenseGroupMasters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ExpenseMasters_PaymentMasters_PaymentId",
                table: "ExpenseMasters",
                column: "PaymentId",
                principalTable: "PaymentMasters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ExpenseMasters_ExpenseGroupMasters_ExpenseGroupId",
                table: "ExpenseMasters");

            migrationBuilder.DropForeignKey(
                name: "FK_ExpenseMasters_PaymentMasters_PaymentId",
                table: "ExpenseMasters");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ExpenseMasters",
                table: "ExpenseMasters");

            migrationBuilder.RenameTable(
                name: "ExpenseMasters",
                newName: "ExpenseMaster");

            migrationBuilder.RenameIndex(
                name: "IX_ExpenseMasters_PaymentId",
                table: "ExpenseMaster",
                newName: "IX_ExpenseMaster_PaymentId");

            migrationBuilder.RenameIndex(
                name: "IX_ExpenseMasters_ExpenseGroupId",
                table: "ExpenseMaster",
                newName: "IX_ExpenseMaster_ExpenseGroupId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ExpenseMaster",
                table: "ExpenseMaster",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ExpenseMaster_ExpenseGroupMasters_ExpenseGroupId",
                table: "ExpenseMaster",
                column: "ExpenseGroupId",
                principalTable: "ExpenseGroupMasters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ExpenseMaster_PaymentMasters_PaymentId",
                table: "ExpenseMaster",
                column: "PaymentId",
                principalTable: "PaymentMasters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
