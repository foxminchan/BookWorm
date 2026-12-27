using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookWorm.Catalog.Infrastructure.Migrations;

[DbContext(typeof(CatalogDbContext))]
[Migration("20261227000000_AddStockAlerts")]
public sealed class AddStockAlerts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "stock_alerts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                book_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false
                ),
                full_name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: true
                ),
                email = table.Column<string>(
                    type: "character varying(255)",
                    maxLength: 255,
                    nullable: false
                ),
                created_at = table.Column<DateTime>(
                    type: "timestamp with time zone",
                    nullable: false,
                    defaultValueSql: "NOW() AT TIME ZONE 'UTC'"
                ),
                notified_at = table.Column<DateTime>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_stock_alerts", x => x.id);
                table.ForeignKey(
                    name: "fk_stock_alerts_books_book_id",
                    column: x => x.book_id,
                    principalTable: "books",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateIndex(
            name: "ix_stock_alerts_book_id",
            table: "stock_alerts",
            column: "book_id",
            filter: "notified_at IS NULL"
        );

        migrationBuilder.CreateIndex(
            name: "ix_stock_alerts_book_id_user_id",
            table: "stock_alerts",
            columns: ["book_id", "user_id"],
            unique: true
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "stock_alerts");
    }
}
