using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace backend.Infrastructure.Entities
{
    /// <inheritdoc />
    public partial class ReferenceDataTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "bookings_status_expiry_idx",
                table: "bookings");

            migrationBuilder.DropCheckConstraint(
                name: "bookings_status_check",
                table: "bookings");

            migrationBuilder.CreateTable(
                name: "catstatus",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catstatus", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "province",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_province", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "baseinfo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cat_status_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_baseinfo", x => x.id);
                    table.ForeignKey(
                        name: "FK_baseinfo_catstatus_cat_status_id",
                        column: x => x.cat_status_id,
                        principalTable: "catstatus",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "city",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    province_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_city", x => x.id);
                    table.ForeignKey(
                        name: "FK_city_province_province_id",
                        column: x => x.province_id,
                        principalTable: "province",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "catstatus",
                columns: new[] { "id", "code", "is_active", "name" },
                values: new object[] { new Guid("d1ad15f7-dcf8-48df-a41d-9a2219a1a001"), "booking-status", true, "Booking status" });

            migrationBuilder.InsertData(
                table: "baseinfo",
                columns: new[] { "id", "cat_status_id", "code", "is_active", "name", "sort_order" },
                values: new object[,]
                {
                    { new Guid("d1ad15f7-dcf8-48df-a41d-9a2219a1a002"), new Guid("d1ad15f7-dcf8-48df-a41d-9a2219a1a001"), "Confirmed", true, "Confirmed", 1 },
                    { new Guid("d1ad15f7-dcf8-48df-a41d-9a2219a1a003"), new Guid("d1ad15f7-dcf8-48df-a41d-9a2219a1a001"), "Cancelled", true, "Cancelled", 2 },
                    { new Guid("d1ad15f7-dcf8-48df-a41d-9a2219a1a004"), new Guid("d1ad15f7-dcf8-48df-a41d-9a2219a1a001"), "Expired", true, "Expired", 3 }
                });

            migrationBuilder.AddColumn<Guid>(
                name: "status_id",
                table: "bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE bookings
                SET status_id = CASE status
                    WHEN 'Confirmed' THEN 'd1ad15f7-dcf8-48df-a41d-9a2219a1a002'::uuid
                    WHEN 'Cancelled' THEN 'd1ad15f7-dcf8-48df-a41d-9a2219a1a003'::uuid
                    WHEN 'Expired' THEN 'd1ad15f7-dcf8-48df-a41d-9a2219a1a004'::uuid
                    ELSE 'd1ad15f7-dcf8-48df-a41d-9a2219a1a002'::uuid
                END
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "status_id",
                table: "bookings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("d1ad15f7-dcf8-48df-a41d-9a2219a1a002"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "status",
                table: "bookings");

            migrationBuilder.CreateIndex(
                name: "bookings_status_expiry_idx",
                table: "bookings",
                columns: new[] { "salon_id", "status_id", "hold_expires_at" });

            migrationBuilder.CreateIndex(
                name: "IX_bookings_status_id",
                table: "bookings",
                column: "status_id");

            migrationBuilder.CreateIndex(
                name: "baseinfo_cat_status_code_key",
                table: "baseinfo",
                columns: new[] { "cat_status_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "catstatus_code_key",
                table: "catstatus",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "city_province_code_key",
                table: "city",
                columns: new[] { "province_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "province_code_key",
                table: "province",
                column: "code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_bookings_baseinfo_status_id",
                table: "bookings",
                column: "status_id",
                principalTable: "baseinfo",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_bookings_baseinfo_status_id",
                table: "bookings");

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "bookings",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE bookings
                SET status = CASE status_id
                    WHEN 'd1ad15f7-dcf8-48df-a41d-9a2219a1a003'::uuid THEN 'Cancelled'
                    WHEN 'd1ad15f7-dcf8-48df-a41d-9a2219a1a004'::uuid THEN 'Expired'
                    ELSE 'Confirmed'
                END
                """);

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "bookings",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Confirmed",
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true);

            migrationBuilder.DropIndex(
                name: "bookings_status_expiry_idx",
                table: "bookings");

            migrationBuilder.DropIndex(
                name: "IX_bookings_status_id",
                table: "bookings");

            migrationBuilder.DropTable(
                name: "baseinfo");

            migrationBuilder.DropTable(
                name: "city");

            migrationBuilder.DropTable(
                name: "catstatus");

            migrationBuilder.DropTable(
                name: "province");

            migrationBuilder.DropColumn(
                name: "status_id",
                table: "bookings");

            migrationBuilder.CreateIndex(
                name: "bookings_status_expiry_idx",
                table: "bookings",
                columns: new[] { "salon_id", "status", "hold_expires_at" });

            migrationBuilder.AddCheckConstraint(
                name: "bookings_status_check",
                table: "bookings",
                sql: "status IN ('Confirmed', 'Cancelled', 'Expired')");
        }
    }
}
