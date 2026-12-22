using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RupeeWise.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddUserIsolation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // No user exists to own current rows. xmin is a Postgres system column and is not created here.
            migrationBuilder.Sql("""
                DELETE FROM "ExpenseMasters";
                DELETE FROM "CardMasters";
                DELETE FROM "BankMasters";
                DELETE FROM "CashMasters";
                DELETE FROM "PaymentMasters";
                DELETE FROM "ExpenseGroupMasters";
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "UserId",
                table: "PaymentMasters",
                type: "uuid",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "UserId",
                table: "ExpenseMasters",
                type: "uuid",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "UserId",
                table: "ExpenseGroupMasters",
                type: "uuid",
                nullable: false);

            migrationBuilder.CreateTable(
                name: "UserOnboarding",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SeededAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserOnboarding", x => x.UserId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentMasters_UserId",
                table: "PaymentMasters",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseMasters_UserId",
                table: "ExpenseMasters",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseGroupMasters_UserId",
                table: "ExpenseGroupMasters",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseGroupMasters_UserId_Name",
                table: "ExpenseGroupMasters",
                columns: new[] { "UserId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserOnboarding");

            migrationBuilder.DropIndex(
                name: "IX_PaymentMasters_UserId",
                table: "PaymentMasters");

            migrationBuilder.DropIndex(
                name: "IX_ExpenseMasters_UserId",
                table: "ExpenseMasters");

            migrationBuilder.DropIndex(
                name: "IX_ExpenseGroupMasters_UserId",
                table: "ExpenseGroupMasters");

            migrationBuilder.DropIndex(
                name: "IX_ExpenseGroupMasters_UserId_Name",
                table: "ExpenseGroupMasters");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "PaymentMasters");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "ExpenseMasters");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "ExpenseGroupMasters");
        }
    }
}
