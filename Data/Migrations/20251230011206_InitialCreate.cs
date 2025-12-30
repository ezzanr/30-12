using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory_Management.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "ASSET");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastUpdated",
                table: "EMPLOYEE",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastUpdated",
                table: "EMPLOYEE");

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "ASSET",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
