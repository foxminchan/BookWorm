using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookWorm.Ordering.WebHooks.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261231110058_AddWebhookSubscriptionAutoDisable : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "consecutive_failure_count",
            table: "subscriptions",
            type: "integer",
            nullable: false,
            defaultValue: 0
        );

        migrationBuilder.AddColumn<string>(
            name: "disabled_reason",
            table: "subscriptions",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "consecutive_failure_count", table: "subscriptions");

        migrationBuilder.DropColumn(name: "disabled_reason", table: "subscriptions");
    }
}
