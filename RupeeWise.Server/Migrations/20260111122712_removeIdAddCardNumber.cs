using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace RupeeWise.Server.Migrations
{
    /// <inheritdoc />
    public partial class removeIdAddCardNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_CardMasters",
                table: "CardMasters");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "CardMasters");

            migrationBuilder.AddColumn<string>(
                name: "CardNumber",
                table: "CardMasters",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CardMasters",
                table: "CardMasters",
                column: "CardNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_CardMasters",
                table: "CardMasters");

            migrationBuilder.DropColumn(
                name: "CardNumber",
                table: "CardMasters");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "CardMasters",
                type: "integer",
                nullable: false,
                defaultValue: 0)
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddPrimaryKey(
                name: "PK_CardMasters",
                table: "CardMasters",
                column: "Id");
        }
    }
}
