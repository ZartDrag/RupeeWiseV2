using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RupeeWise.Server.Migrations
{
    /// <inheritdoc />
    public partial class changedexpenseactiontypetoenum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Action",
                table: "ExpenseMasters");

            migrationBuilder.AddColumn<int>(
                name: "ExpenseAction",
                table: "ExpenseMasters",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExpenseAction",
                table: "ExpenseMasters");

            migrationBuilder.AddColumn<string>(
                name: "Action",
                table: "ExpenseMasters",
                type: "text",
                nullable: false,
                defaultValue: "");
        }
    }
}
