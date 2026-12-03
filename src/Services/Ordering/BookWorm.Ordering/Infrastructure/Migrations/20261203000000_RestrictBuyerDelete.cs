using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookWorm.Ordering.Infrastructure.Migrations;

[DbContext(typeof(OrderingDbContext))]
[Migration("20261203000000_RestrictBuyerDelete")]
public sealed class RestrictBuyerDelete : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "fk_orders_buyers_buyer_id", table: "orders");

        migrationBuilder.AddForeignKey(
            name: "fk_orders_buyers_buyer_id",
            table: "orders",
            column: "buyer_id",
            principalTable: "buyers",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "fk_orders_buyers_buyer_id", table: "orders");

        migrationBuilder.AddForeignKey(
            name: "fk_orders_buyers_buyer_id",
            table: "orders",
            column: "buyer_id",
            principalTable: "buyers",
            principalColumn: "id",
            onDelete: ReferentialAction.SetNull
        );
    }
}
