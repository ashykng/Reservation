using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Infrastructure.Entities
{
    /// <inheritdoc />
    public partial class BookingLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "bookings",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Confirmed");

            migrationBuilder.CreateIndex(
                name: "payments_salon_idempotency_key",
                table: "payments",
                columns: new[] { "salon_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "bookings_status_expiry_idx",
                table: "bookings",
                columns: new[] { "salon_id", "status", "hold_expires_at" });

            migrationBuilder.AddCheckConstraint(
                name: "bookings_status_check",
                table: "bookings",
                sql: "status IN ('Confirmed', 'Cancelled', 'Expired')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "payments_salon_idempotency_key",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "bookings_status_expiry_idx",
                table: "bookings");

            migrationBuilder.DropCheckConstraint(
                name: "bookings_status_check",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "status",
                table: "bookings");
        }
    }
}
