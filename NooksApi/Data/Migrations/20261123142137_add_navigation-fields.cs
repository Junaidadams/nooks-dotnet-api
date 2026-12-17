using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NooksApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class add_navigationfields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_listing_claims_asp_net_users_reviewed_by_id",
                table: "listing_claims");

            migrationBuilder.DropForeignKey(
                name: "fk_listing_claims_asp_net_users_user_id",
                table: "listing_claims");

            migrationBuilder.DropForeignKey(
                name: "fk_listing_photos_asp_net_users_uploaded_by_id",
                table: "listing_photos");

            migrationBuilder.DropForeignKey(
                name: "fk_reports_asp_net_users_reporter_id",
                table: "reports");

            migrationBuilder.DropForeignKey(
                name: "fk_reports_asp_net_users_resolved_by_id",
                table: "reports");

            migrationBuilder.DropForeignKey(
                name: "fk_reviews_asp_net_users_user_id",
                table: "reviews");

            migrationBuilder.DropForeignKey(
                name: "fk_saved_listings_asp_net_users_user_id",
                table: "saved_listings");

            migrationBuilder.AddForeignKey(
                name: "fk_listing_claims_users_reviewed_by_id",
                table: "listing_claims",
                column: "reviewed_by_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_listing_claims_users_user_id",
                table: "listing_claims",
                column: "user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_listing_photos_users_uploaded_by_id",
                table: "listing_photos",
                column: "uploaded_by_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_reports_users_reporter_id",
                table: "reports",
                column: "reporter_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_reports_users_resolved_by_id",
                table: "reports",
                column: "resolved_by_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_reviews_users_user_id",
                table: "reviews",
                column: "user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_saved_listings_users_user_id",
                table: "saved_listings",
                column: "user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_listing_claims_users_reviewed_by_id",
                table: "listing_claims");

            migrationBuilder.DropForeignKey(
                name: "fk_listing_claims_users_user_id",
                table: "listing_claims");

            migrationBuilder.DropForeignKey(
                name: "fk_listing_photos_users_uploaded_by_id",
                table: "listing_photos");

            migrationBuilder.DropForeignKey(
                name: "fk_reports_users_reporter_id",
                table: "reports");

            migrationBuilder.DropForeignKey(
                name: "fk_reports_users_resolved_by_id",
                table: "reports");

            migrationBuilder.DropForeignKey(
                name: "fk_reviews_users_user_id",
                table: "reviews");

            migrationBuilder.DropForeignKey(
                name: "fk_saved_listings_users_user_id",
                table: "saved_listings");

            migrationBuilder.AddForeignKey(
                name: "fk_listing_claims_asp_net_users_reviewed_by_id",
                table: "listing_claims",
                column: "reviewed_by_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_listing_claims_asp_net_users_user_id",
                table: "listing_claims",
                column: "user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_listing_photos_asp_net_users_uploaded_by_id",
                table: "listing_photos",
                column: "uploaded_by_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_reports_asp_net_users_reporter_id",
                table: "reports",
                column: "reporter_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_reports_asp_net_users_resolved_by_id",
                table: "reports",
                column: "resolved_by_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_reviews_asp_net_users_user_id",
                table: "reviews",
                column: "user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_saved_listings_asp_net_users_user_id",
                table: "saved_listings",
                column: "user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
