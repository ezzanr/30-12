using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Inventory_Management.Data.Migrations
{
    public partial class AddLastUpdatedFields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastUpdated",
                table: "ASSET",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastUpdated",
                table: "ASSIGNMENT",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.DropColumn(
                name: "LastUpdated",
                table: "ASSIGNMENT");

            migrationBuilder.DropColumn(
                name: "LastUpdated",
                table: "ASSET");
        }
    }
}