using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Infrastructure.Entities
{
    /// <inheritdoc />
    public partial class SalonIdentityAndManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "identity_user_id",
                table: "users",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "can_manage",
                table: "salon_positions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_users_identity_user_id",
                table: "users",
                column: "identity_user_id",
                unique: true);

            migrationBuilder.Sql("UPDATE salon_positions SET can_manage = TRUE WHERE lower(name) = 'owner'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_users_identity_user_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "identity_user_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "can_manage",
                table: "salon_positions");
        }
    }
}
