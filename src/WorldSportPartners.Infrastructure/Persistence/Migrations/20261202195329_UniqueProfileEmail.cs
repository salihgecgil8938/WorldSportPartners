using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorldSportPartners.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UniqueProfileEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_user_profiles_Email",
                table: "user_profiles");

            migrationBuilder.CreateIndex(
                name: "IX_user_profiles_Email",
                table: "user_profiles",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_user_profiles_Email",
                table: "user_profiles");

            migrationBuilder.CreateIndex(
                name: "IX_user_profiles_Email",
                table: "user_profiles",
                column: "Email");
        }
    }
}
