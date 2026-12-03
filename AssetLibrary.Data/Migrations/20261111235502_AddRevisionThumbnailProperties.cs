using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetLibrary.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRevisionThumbnailProperties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ThumbnailGeneratedOn",
                table: "Revisions",
                type: "DATETIME2(3)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ThumbnailPath",
                table: "Revisions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ThumbnailGeneratedOn",
                table: "Revisions");

            migrationBuilder.DropColumn(
                name: "ThumbnailPath",
                table: "Revisions");
        }
    }
}
