using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocumentSearchApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveUnusedUpdatedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Documents");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Documents",
                type: "datetime2",
                nullable: true);
        }
    }
}
