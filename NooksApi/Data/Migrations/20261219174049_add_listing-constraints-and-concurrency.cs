using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace NooksApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class add_listingconstraintsandconcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Point>(
                name: "location",
                table: "listings",
                type: "geography(Point,4326)",
                nullable: false,
                oldClrType: typeof(Point),
                oldType: "geography(Point,4326)",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "certificate_expires_on",
                table: "listings",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "listings",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddCheckConstraint(
                name: "ck_reviews_rating_range",
                table: "reviews",
                sql: "rating BETWEEN 1 AND 5");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_reviews_rating_range",
                table: "reviews");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "listings");

            migrationBuilder.AlterColumn<Point>(
                name: "location",
                table: "listings",
                type: "geography(Point,4326)",
                nullable: true,
                oldClrType: typeof(Point),
                oldType: "geography(Point,4326)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "certificate_expires_on",
                table: "listings",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);
        }
    }
}
