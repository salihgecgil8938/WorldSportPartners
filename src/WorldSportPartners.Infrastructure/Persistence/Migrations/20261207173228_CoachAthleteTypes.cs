using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorldSportPartners.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CoachAthleteTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AthleteStartYear",
                table: "user_profiles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CoachHourlyCurrency",
                table: "user_profiles",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CoachHourlyRate",
                table: "user_profiles",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CoachStartYear",
                table: "user_profiles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsAthlete",
                table: "user_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCoach",
                table: "user_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Intent",
                table: "partner_requests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_user_profiles_IsCoach",
                table: "user_profiles",
                column: "IsCoach");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_user_profiles_IsCoach",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "AthleteStartYear",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "CoachHourlyCurrency",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "CoachHourlyRate",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "CoachStartYear",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "IsAthlete",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "IsCoach",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "Intent",
                table: "partner_requests");
        }
    }
}
