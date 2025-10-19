using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DersProgramiMVC.Migrations
{
    /// <inheritdoc />
    public partial class AddPendingEmailAndTelefonToOgretmen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PendingEmail",
                table: "Ogretmenler",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Telefon",
                table: "Ogretmenler",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PendingEmail",
                table: "Ogretmenler");

            migrationBuilder.DropColumn(
                name: "Telefon",
                table: "Ogretmenler");
        }
    }
}
