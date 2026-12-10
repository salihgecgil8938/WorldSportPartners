using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorldSportPartners.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UserProfileSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAt",
                table: "user_profiles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_profiles_DeletedAt",
                table: "user_profiles",
                column: "DeletedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_user_profiles_DeletedAt",
                table: "user_profiles");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "user_profiles");
        }
    }
}
