using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace RupeeWise.Server.Migrations
{
    /// <inheritdoc />
    public partial class TPT_Config_PaymentMaster : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_CardMasters",
                table: "CardMasters");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BankMasters",
                table: "BankMasters");

            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "CashMasters",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "CardMasters",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "BankMasters",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "PK_CardMasters",
                table: "CardMasters",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_BankMasters",
                table: "BankMasters",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "PaymentMasters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentMasters", x => x.Id);
                });

            migrationBuilder.AddForeignKey(
                name: "FK_BankMasters_PaymentMasters_Id",
                table: "BankMasters",
                column: "Id",
                principalTable: "PaymentMasters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CardMasters_PaymentMasters_Id",
                table: "CardMasters",
                column: "Id",
                principalTable: "PaymentMasters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CashMasters_PaymentMasters_Id",
                table: "CashMasters",
                column: "Id",
                principalTable: "PaymentMasters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BankMasters_PaymentMasters_Id",
                table: "BankMasters");

            migrationBuilder.DropForeignKey(
                name: "FK_CardMasters_PaymentMasters_Id",
                table: "CardMasters");

            migrationBuilder.DropForeignKey(
                name: "FK_CashMasters_PaymentMasters_Id",
                table: "CashMasters");

            migrationBuilder.DropTable(
                name: "PaymentMasters");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CardMasters",
                table: "CardMasters");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BankMasters",
                table: "BankMasters");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "CardMasters");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "BankMasters");

            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "CashMasters",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddPrimaryKey(
                name: "PK_CardMasters",
                table: "CardMasters",
                column: "CardNumber");

            migrationBuilder.AddPrimaryKey(
                name: "PK_BankMasters",
                table: "BankMasters",
                column: "AccountNumber");
        }
    }
}
