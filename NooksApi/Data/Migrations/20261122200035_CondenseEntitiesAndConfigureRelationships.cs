using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NooksApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class CondenseEntitiesAndConfigureRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_listings_certifiers_certifier_id",
                table: "listings");

            migrationBuilder.DropForeignKey(
                name: "fk_listings_users_last_verified_by_id",
                table: "listings");

            migrationBuilder.DropForeignKey(
                name: "fk_listings_users_submitted_by_id",
                table: "listings");

            migrationBuilder.DropTable(
                name: "categories");

            migrationBuilder.DropTable(
                name: "geocode_cache_entries");

            migrationBuilder.DropTable(
                name: "listing_issue_reports");

            migrationBuilder.DropTable(
                name: "listing_owners");

            migrationBuilder.DropTable(
                name: "review_reports");

            migrationBuilder.DropTable(
                name: "user_certifier_preferences");

            migrationBuilder.DropIndex(
                name: "ix_outbox_emails_next_attempt_at",
                table: "outbox_emails");

            migrationBuilder.DropIndex(
                name: "ix_outbox_emails_status",
                table: "outbox_emails");

            migrationBuilder.DropIndex(
                name: "ix_listing_claims_listing_id",
                table: "listing_claims");

            migrationBuilder.DropColumn(
                name: "category",
                table: "listings");

            migrationBuilder.AddColumn<int>(
                name: "category",
                table: "listings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<List<int>>(
                name: "preferred_certifier_ids",
                table: "AspNetUsers",
                type: "integer[]",
                nullable: false);

            migrationBuilder.CreateTable(
                name: "reports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    listing_id = table.Column<Guid>(type: "uuid", nullable: true),
                    review_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reporter_id = table.Column<Guid>(type: "uuid", nullable: true),
                    listing_reason = table.Column<int>(type: "integer", nullable: true),
                    review_reason = table.Column<int>(type: "integer", nullable: true),
                    details = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    resolved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    resolved_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                    resolution = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reports", x => x.id);
                    table.CheckConstraint("ck_reports_exactly_one_target", "(listing_id IS NULL) <> (review_id IS NULL)");
                    table.CheckConstraint("ck_reports_reason_matches_target", "(listing_id IS NOT NULL AND listing_reason IS NOT NULL AND review_reason IS NULL) OR (review_id IS NOT NULL AND review_reason IS NOT NULL AND listing_reason IS NULL)");
                    table.ForeignKey(
                        name: "fk_reports_asp_net_users_reporter_id",
                        column: x => x.reporter_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_reports_asp_net_users_resolved_by_id",
                        column: x => x.resolved_by_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_reports_listings_listing_id",
                        column: x => x.listing_id,
                        principalTable: "listings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_reports_reviews_review_id",
                        column: x => x.review_id,
                        principalTable: "reviews",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_reviews_user_id",
                table: "reviews",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_emails_status_next_attempt_at",
                table: "outbox_emails",
                columns: new[] { "status", "next_attempt_at" });

            migrationBuilder.CreateIndex(
                name: "ix_listings_location",
                table: "listings",
                column: "location")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "ix_listing_photos_uploaded_by_id",
                table: "listing_photos",
                column: "uploaded_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_listing_claims_listing_id_status",
                table: "listing_claims",
                columns: new[] { "listing_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_listing_claims_reviewed_by_id",
                table: "listing_claims",
                column: "reviewed_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_listing_claims_user_id",
                table: "listing_claims",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_actor_id",
                table: "audit_entries",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_entity_type_entity_id",
                table: "audit_entries",
                columns: new[] { "entity_type", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "ix_reports_listing_id",
                table: "reports",
                column: "listing_id");

            migrationBuilder.CreateIndex(
                name: "ix_reports_reporter_id",
                table: "reports",
                column: "reporter_id");

            migrationBuilder.CreateIndex(
                name: "ix_reports_resolved_at",
                table: "reports",
                column: "resolved_at");

            migrationBuilder.CreateIndex(
                name: "ix_reports_resolved_by_id",
                table: "reports",
                column: "resolved_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_reports_review_id_reporter_id",
                table: "reports",
                columns: new[] { "review_id", "reporter_id" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_audit_entries_asp_net_users_actor_id",
                table: "audit_entries",
                column: "actor_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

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
                name: "fk_listings_certifiers_certifier_id",
                table: "listings",
                column: "certifier_id",
                principalTable: "certifiers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_listings_users_last_verified_by_id",
                table: "listings",
                column: "last_verified_by_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_listings_users_submitted_by_id",
                table: "listings",
                column: "submitted_by_id",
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_audit_entries_asp_net_users_actor_id",
                table: "audit_entries");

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
                name: "fk_listings_certifiers_certifier_id",
                table: "listings");

            migrationBuilder.DropForeignKey(
                name: "fk_listings_users_last_verified_by_id",
                table: "listings");

            migrationBuilder.DropForeignKey(
                name: "fk_listings_users_submitted_by_id",
                table: "listings");

            migrationBuilder.DropForeignKey(
                name: "fk_reviews_asp_net_users_user_id",
                table: "reviews");

            migrationBuilder.DropForeignKey(
                name: "fk_saved_listings_asp_net_users_user_id",
                table: "saved_listings");

            migrationBuilder.DropTable(
                name: "reports");

            migrationBuilder.DropIndex(
                name: "ix_reviews_user_id",
                table: "reviews");

            migrationBuilder.DropIndex(
                name: "ix_outbox_emails_status_next_attempt_at",
                table: "outbox_emails");

            migrationBuilder.DropIndex(
                name: "ix_listings_location",
                table: "listings");

            migrationBuilder.DropIndex(
                name: "ix_listing_photos_uploaded_by_id",
                table: "listing_photos");

            migrationBuilder.DropIndex(
                name: "ix_listing_claims_listing_id_status",
                table: "listing_claims");

            migrationBuilder.DropIndex(
                name: "ix_listing_claims_reviewed_by_id",
                table: "listing_claims");

            migrationBuilder.DropIndex(
                name: "ix_listing_claims_user_id",
                table: "listing_claims");

            migrationBuilder.DropIndex(
                name: "ix_audit_entries_actor_id",
                table: "audit_entries");

            migrationBuilder.DropIndex(
                name: "ix_audit_entries_entity_type_entity_id",
                table: "audit_entries");

            migrationBuilder.DropColumn(
                name: "preferred_certifier_ids",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "category",
                table: "listings");

            migrationBuilder.AddColumn<string>(
                name: "category",
                table: "listings",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "categories",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    icon = table.Column<string>(type: "text", nullable: true),
                    name = table.Column<string>(type: "text", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categories", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "geocode_cache_entries",
                columns: table => new
                {
                    key = table.Column<string>(type: "text", nullable: false),
                    cached_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    result_json = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_geocode_cache_entries", x => x.key);
                });

            migrationBuilder.CreateTable(
                name: "listing_issue_reports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    details = table.Column<string>(type: "text", nullable: true),
                    listing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reporter_id = table.Column<Guid>(type: "uuid", nullable: true),
                    resolved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    type = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_listing_issue_reports", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "listing_owners",
                columns: table => new
                {
                    listing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    granted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_listing_owners", x => new { x.listing_id, x.user_id });
                    table.ForeignKey(
                        name: "fk_listing_owners_listings_listing_id",
                        column: x => x.listing_id,
                        principalTable: "listings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_reports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    reporter_id = table.Column<Guid>(type: "uuid", nullable: false),
                    resolution = table.Column<string>(type: "text", nullable: true),
                    resolved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    review_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_review_reports", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "user_certifier_preferences",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    certifier_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_certifier_preferences", x => new { x.user_id, x.certifier_id });
                    table.ForeignKey(
                        name: "fk_user_certifier_preferences_certifiers_certifier_id",
                        column: x => x.certifier_id,
                        principalTable: "certifiers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_emails_next_attempt_at",
                table: "outbox_emails",
                column: "next_attempt_at");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_emails_status",
                table: "outbox_emails",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_listing_claims_listing_id",
                table: "listing_claims",
                column: "listing_id");

            migrationBuilder.CreateIndex(
                name: "ix_listing_issue_reports_listing_id",
                table: "listing_issue_reports",
                column: "listing_id");

            migrationBuilder.CreateIndex(
                name: "ix_review_reports_review_id_reporter_id",
                table: "review_reports",
                columns: new[] { "review_id", "reporter_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_certifier_preferences_certifier_id",
                table: "user_certifier_preferences",
                column: "certifier_id");

            migrationBuilder.AddForeignKey(
                name: "fk_listings_certifiers_certifier_id",
                table: "listings",
                column: "certifier_id",
                principalTable: "certifiers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_listings_users_last_verified_by_id",
                table: "listings",
                column: "last_verified_by_id",
                principalTable: "AspNetUsers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_listings_users_submitted_by_id",
                table: "listings",
                column: "submitted_by_id",
                principalTable: "AspNetUsers",
                principalColumn: "id");
        }
    }
}
