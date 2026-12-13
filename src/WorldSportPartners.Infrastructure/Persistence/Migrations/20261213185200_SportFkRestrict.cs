using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorldSportPartners.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SportFkRestrict : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_partner_requests_sports_SportId",
                table: "partner_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_sport_profiles_sports_SportId",
                table: "sport_profiles");

            migrationBuilder.AddForeignKey(
                name: "FK_partner_requests_sports_SportId",
                table: "partner_requests",
                column: "SportId",
                principalTable: "sports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_sport_profiles_sports_SportId",
                table: "sport_profiles",
                column: "SportId",
                principalTable: "sports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_partner_requests_sports_SportId",
                table: "partner_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_sport_profiles_sports_SportId",
                table: "sport_profiles");

            migrationBuilder.AddForeignKey(
                name: "FK_partner_requests_sports_SportId",
                table: "partner_requests",
                column: "SportId",
                principalTable: "sports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_sport_profiles_sports_SportId",
                table: "sport_profiles",
                column: "SportId",
                principalTable: "sports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
