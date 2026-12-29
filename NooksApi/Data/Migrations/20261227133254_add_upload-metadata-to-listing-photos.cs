using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NooksApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class add_uploadmetadatatolistingphotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "height",
                table: "listing_photos",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "size_bytes",
                table: "listing_photos",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "width",
                table: "listing_photos",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "height",
                table: "listing_photos");

            migrationBuilder.DropColumn(
                name: "size_bytes",
                table: "listing_photos");

            migrationBuilder.DropColumn(
                name: "width",
                table: "listing_photos");
        }
    }
}
