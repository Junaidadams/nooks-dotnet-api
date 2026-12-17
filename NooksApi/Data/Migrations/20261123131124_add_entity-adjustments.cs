using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NooksApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class add_entityadjustments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "active",
                table: "reviews",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "active",
                table: "opening_periods",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "active",
                table: "listings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "active",
                table: "listing_photos",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "active",
                table: "reviews");

            migrationBuilder.DropColumn(
                name: "active",
                table: "opening_periods");

            migrationBuilder.DropColumn(
                name: "active",
                table: "listings");

            migrationBuilder.DropColumn(
                name: "active",
                table: "listing_photos");
        }
    }
}
