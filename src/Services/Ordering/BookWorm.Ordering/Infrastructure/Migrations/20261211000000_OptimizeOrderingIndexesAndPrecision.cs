using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookWorm.Ordering.Infrastructure.Migrations;

[DbContext(typeof(OrderingDbContext))]
[Migration("20261211000000_OptimizeOrderingIndexesAndPrecision")]
public sealed class OptimizeOrderingIndexesAndPrecision : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<decimal>(
            name: "price",
            table: "order_items",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric"
        );

        migrationBuilder.DropIndex(name: "ix_orders_buyer_id_created_at", table: "orders");

        migrationBuilder.DropIndex(name: "ix_orders_status_created_at", table: "orders");

        migrationBuilder.DropIndex(name: "ix_orders_created_at", table: "orders");

        migrationBuilder.CreateIndex(
            name: "ix_orders_buyer_id_created_at",
            table: "orders",
            columns: ["buyer_id", "created_at"],
            filter: "is_deleted = false"
        );

        migrationBuilder.CreateIndex(
            name: "ix_orders_status_created_at",
            table: "orders",
            columns: ["status", "created_at"],
            filter: "is_deleted = false"
        );

        migrationBuilder.CreateIndex(
            name: "ix_orders_created_at",
            table: "orders",
            column: "created_at",
            filter: "is_deleted = false"
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<decimal>(
            name: "price",
            table: "order_items",
            type: "numeric",
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2
        );

        migrationBuilder.DropIndex(name: "ix_orders_buyer_id_created_at", table: "orders");

        migrationBuilder.DropIndex(name: "ix_orders_status_created_at", table: "orders");

        migrationBuilder.DropIndex(name: "ix_orders_created_at", table: "orders");

        migrationBuilder.CreateIndex(
            name: "ix_orders_buyer_id_created_at",
            table: "orders",
            columns: ["buyer_id", "created_at"]
        );

        migrationBuilder.CreateIndex(
            name: "ix_orders_status_created_at",
            table: "orders",
            columns: ["status", "created_at"]
        );

        migrationBuilder.CreateIndex(
            name: "ix_orders_created_at",
            table: "orders",
            column: "created_at"
        );
    }
}
