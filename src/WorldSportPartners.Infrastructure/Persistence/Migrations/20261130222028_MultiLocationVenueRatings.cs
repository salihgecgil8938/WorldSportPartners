using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorldSportPartners.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MultiLocationVenueRatings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "AvgCommunication",
                table: "user_profiles",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "AvgReliability",
                table: "user_profiles",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "AvgSkillMatch",
                table: "user_profiles",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "AvgSportsmanship",
                table: "user_profiles",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "OverallRating",
                table: "user_profiles",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "PreferredVenue",
                table: "user_profiles",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RatingCount",
                table: "user_profiles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "training_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PartnerRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: true),
                    VenueName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    FromConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    ToConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    FromConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ToConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_training_sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_training_sessions_locations_LocationId",
                        column: x => x.LocationId,
                        principalTable: "locations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_training_sessions_partner_requests_PartnerRequestId",
                        column: x => x.PartnerRequestId,
                        principalTable: "partner_requests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_training_sessions_user_profiles_CreatedByProfileId",
                        column: x => x.CreatedByProfileId,
                        principalTable: "user_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_location_availabilities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_location_availabilities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_location_availabilities_locations_LocationId",
                        column: x => x.LocationId,
                        principalTable: "locations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_location_availabilities_user_profiles_UserProfileId",
                        column: x => x.UserProfileId,
                        principalTable: "user_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "partner_ratings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TrainingSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromUserProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToUserProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reliability = table.Column<int>(type: "integer", nullable: false),
                    SkillMatch = table.Column<int>(type: "integer", nullable: false),
                    Sportsmanship = table.Column<int>(type: "integer", nullable: false),
                    Communication = table.Column<int>(type: "integer", nullable: false),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_partner_ratings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_partner_ratings_training_sessions_TrainingSessionId",
                        column: x => x.TrainingSessionId,
                        principalTable: "training_sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_partner_ratings_user_profiles_FromUserProfileId",
                        column: x => x.FromUserProfileId,
                        principalTable: "user_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_partner_ratings_user_profiles_ToUserProfileId",
                        column: x => x.ToUserProfileId,
                        principalTable: "user_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_partner_ratings_FromUserProfileId",
                table: "partner_ratings",
                column: "FromUserProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_partner_ratings_ToUserProfileId",
                table: "partner_ratings",
                column: "ToUserProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_partner_ratings_TrainingSessionId_FromUserProfileId",
                table: "partner_ratings",
                columns: new[] { "TrainingSessionId", "FromUserProfileId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_training_sessions_CreatedByProfileId",
                table: "training_sessions",
                column: "CreatedByProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_training_sessions_LocationId",
                table: "training_sessions",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_training_sessions_PartnerRequestId",
                table: "training_sessions",
                column: "PartnerRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_user_location_availabilities_LocationId_FromDate_ToDate",
                table: "user_location_availabilities",
                columns: new[] { "LocationId", "FromDate", "ToDate" });

            migrationBuilder.CreateIndex(
                name: "IX_user_location_availabilities_UserProfileId_FromDate_ToDate",
                table: "user_location_availabilities",
                columns: new[] { "UserProfileId", "FromDate", "ToDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "partner_ratings");

            migrationBuilder.DropTable(
                name: "user_location_availabilities");

            migrationBuilder.DropTable(
                name: "training_sessions");

            migrationBuilder.DropColumn(
                name: "AvgCommunication",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "AvgReliability",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "AvgSkillMatch",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "AvgSportsmanship",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "OverallRating",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "PreferredVenue",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "RatingCount",
                table: "user_profiles");
        }
    }
}
