using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookWorm.Catalog.Infrastructure.Migrations;

[DbContext(typeof(CatalogDbContext))]
[Migration("20261211000000_OptimizeCatalogIndexes")]
public sealed class OptimizeCatalogIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "ix_books_name", table: "books");

        migrationBuilder.DropIndex(name: "ix_books_status", table: "books");

        migrationBuilder.CreateIndex(
            name: "ix_books_name",
            table: "books",
            column: "name",
            filter: "is_deleted = false"
        );

        migrationBuilder.CreateIndex(
            name: "ix_books_status",
            table: "books",
            column: "status",
            filter: "is_deleted = false"
        );

        migrationBuilder.CreateIndex(
            name: "ix_book_authors_book_id_author_id",
            table: "book_authors",
            columns: ["book_id", "author_id"],
            unique: true
        );

        migrationBuilder.CreateIndex(name: "ix_authors_name", table: "authors", column: "name");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "ix_books_name", table: "books");

        migrationBuilder.DropIndex(name: "ix_books_status", table: "books");

        migrationBuilder.DropIndex(
            name: "ix_book_authors_book_id_author_id",
            table: "book_authors"
        );

        migrationBuilder.DropIndex(name: "ix_authors_name", table: "authors");

        migrationBuilder.CreateIndex(name: "ix_books_name", table: "books", column: "name");

        migrationBuilder.CreateIndex(name: "ix_books_status", table: "books", column: "status");
    }
}
