using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookWorm.Ordering.WebHooks.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261229060817_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "subscriptions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false
                ),
                target_url = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false
                ),
                signing_secret = table.Column<string>(
                    type: "character varying(255)",
                    maxLength: 255,
                    nullable: false
                ),
                previous_signing_secret = table.Column<string>(
                    type: "character varying(255)",
                    maxLength: 255,
                    nullable: true
                ),
                previous_secret_expires_at = table.Column<DateTime>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                is_active = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: true
                ),
                event_types = table.Column<string[]>(type: "text[]", nullable: false),
                created_at = table.Column<DateTime>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                last_modified_at = table.Column<DateTime>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_subscriptions", x => x.id);
            }
        );

        migrationBuilder.CreateTable(
            name: "deliveries",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                subscription_id = table.Column<Guid>(type: "uuid", nullable: false),
                event_id = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false
                ),
                event_type = table.Column<string>(
                    type: "character varying(50)",
                    maxLength: 50,
                    nullable: false
                ),
                payload = table.Column<string>(type: "text", nullable: false),
                status = table.Column<byte>(type: "smallint", nullable: false),
                attempt_count = table.Column<int>(type: "integer", nullable: false),
                last_response_status_code = table.Column<int>(type: "integer", nullable: true),
                last_error = table.Column<string>(
                    type: "character varying(1000)",
                    maxLength: 1000,
                    nullable: true
                ),
                delivered_at = table.Column<DateTime>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                created_at = table.Column<DateTime>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                last_modified_at = table.Column<DateTime>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_deliveries", x => x.id);
                table.ForeignKey(
                    name: "fk_deliveries_subscriptions_subscription_id",
                    column: x => x.subscription_id,
                    principalTable: "subscriptions",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateIndex(
            name: "ix_deliveries_subscription_id_created_at",
            table: "deliveries",
            columns: new[] { "subscription_id", "created_at" }
        );

        migrationBuilder.CreateIndex(
            name: "ix_deliveries_subscription_id_event_id",
            table: "deliveries",
            columns: new[] { "subscription_id", "event_id" },
            unique: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "deliveries");

        migrationBuilder.DropTable(name: "subscriptions");
    }
}
