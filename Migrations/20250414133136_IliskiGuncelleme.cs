using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DersProgramiMVC.Migrations
{
    /// <inheritdoc />
    public partial class IliskiGuncelleme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<TimeSpan>(
                name: "Sure",
                table: "DersProgramlari",
                type: "time",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "Sure",
                table: "DersProgramlari",
                type: "int",
                nullable: false,
                oldClrType: typeof(TimeSpan),
                oldType: "time");
        }
    }
}
