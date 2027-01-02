using BookWorm.Catalog.Domain.AggregatesModel.AuthorAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.Catalog.Features.Authors.Create;
using BookWorm.Catalog.Features.Books.Create;
using BookWorm.Catalog.Features.Books.List;
using BookWorm.Catalog.Features.Categories.Create;
using BookWorm.Catalog.Features.Publishers.Create;

namespace BookWorm.Catalog.UnitTests;

public sealed class CatalogCustomization : ICustomization
{
    public void Customize(IFixture fixture)
    {
        fixture.Register(() =>
            new Author($"Author {Guid.CreateVersion7():N}"[..30])
            {
                Id = AuthorId.From(Guid.CreateVersion7()),
            }
        );

        fixture.Register(() =>
            new Category($"Category {Guid.CreateVersion7():N}"[..30])
            {
                Id = CategoryId.From(Guid.CreateVersion7()),
            }
        );

        fixture.Register(() =>
            new Publisher($"Publisher {Guid.CreateVersion7():N}"[..30])
            {
                Id = PublisherId.From(Guid.CreateVersion7()),
            }
        );

        fixture.Register(() =>
            new Book(
                $"Book {Guid.CreateVersion7():N}"[..30],
                $"Description {Guid.CreateVersion7():N}",
                null,
                100m + Random.Shared.Next(1, 400),
                Random.Shared.Next(1, 99),
                CategoryId.From(Guid.CreateVersion7()),
                PublisherId.From(Guid.CreateVersion7()),
                [AuthorId.From(Guid.CreateVersion7())]
            )
            {
                Id = BookId.From(Guid.CreateVersion7()),
            }
        );

        fixture.Register(() => new CreateAuthorCommand($"Author {Guid.CreateVersion7():N}"[..30]));
        fixture.Register(() =>
            new CreateCategoryCommand($"Category {Guid.CreateVersion7():N}"[..30])
        );
        fixture.Register(() =>
            new CreatePublisherCommand($"Publisher {Guid.CreateVersion7():N}"[..30])
        );

        fixture.Register(() =>
            new CreateBookCommand
            {
                Name = $"Book {Guid.CreateVersion7():N}"[..30],
                Description = $"Description {Guid.CreateVersion7():N}",
                Price = 100m + Random.Shared.Next(1, 400),
                PriceSale = Random.Shared.Next(1, 99),
                CategoryId = Guid.CreateVersion7(),
                PublisherId = Guid.CreateVersion7(),
                AuthorIds = [Guid.CreateVersion7()],
            }
        );

        fixture.Register(() =>
            new ListBooksQuery(
                Random.Shared.Next(1, 10),
                Random.Shared.Next(5, 50),
                nameof(Book.Name),
                Random.Shared.Next(2) == 0
            )
        );
    }
}
