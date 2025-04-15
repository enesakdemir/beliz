using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DersProgramiMVC.Migrations
{
    /// <inheritdoc />
    public partial class AddBolumToDers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Bolum",
                table: "Dersler",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Bolum",
                table: "Dersler");
        }
    }
}
