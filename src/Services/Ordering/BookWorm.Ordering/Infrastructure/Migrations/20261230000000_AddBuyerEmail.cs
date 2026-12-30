using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookWorm.Ordering.Infrastructure.Migrations;

[DbContext(typeof(OrderingDbContext))]
[Migration("20261230000000_AddBuyerEmail")]
public sealed class AddBuyerEmail : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "email",
            table: "buyers",
            type: "character varying(255)",
            maxLength: 255,
            nullable: true
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "email", table: "buyers");
    }
}
