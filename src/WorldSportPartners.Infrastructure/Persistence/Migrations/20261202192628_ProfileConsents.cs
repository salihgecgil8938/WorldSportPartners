using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorldSportPartners.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProfileConsents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ConsentVersion",
                table: "user_profiles",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "MessagingPageConsentAt",
                table: "user_profiles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "MessagingRulesConsentAt",
                table: "user_profiles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PrivacyConsentAt",
                table: "user_profiles",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConsentVersion",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "MessagingPageConsentAt",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "MessagingRulesConsentAt",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "PrivacyConsentAt",
                table: "user_profiles");
        }
    }
}
