using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorldSportPartners.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UrgentPartnerPosts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "urgent_partner_posts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    SportId = table.Column<Guid>(type: "uuid", nullable: false),
                    CityLocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    HiddenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_urgent_partner_posts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_urgent_partner_posts_locations_CityLocationId",
                        column: x => x.CityLocationId,
                        principalTable: "locations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_urgent_partner_posts_sports_SportId",
                        column: x => x.SportId,
                        principalTable: "sports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_urgent_partner_posts_user_profiles_UserProfileId",
                        column: x => x.UserProfileId,
                        principalTable: "user_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_urgent_partner_posts_CityLocationId",
                table: "urgent_partner_posts",
                column: "CityLocationId");

            migrationBuilder.CreateIndex(
                name: "IX_urgent_partner_posts_ExpiresAt",
                table: "urgent_partner_posts",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_urgent_partner_posts_SportId",
                table: "urgent_partner_posts",
                column: "SportId");

            migrationBuilder.CreateIndex(
                name: "IX_urgent_partner_posts_UserProfileId_CreatedAt",
                table: "urgent_partner_posts",
                columns: new[] { "UserProfileId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "urgent_partner_posts");
        }
    }
}
