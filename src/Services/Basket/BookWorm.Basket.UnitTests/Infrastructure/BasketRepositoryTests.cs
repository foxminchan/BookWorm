using BookWorm.Basket.Domain;
using BookWorm.Basket.Infrastructure.Repositories;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace BookWorm.Basket.UnitTests.Infrastructure;

public sealed class BasketRepositoryTests
{
    private static BasketRepository CreateRepository(Action<Expiration>? onExpiration = null)
    {
        byte[]? storedBytes = null;
        var databaseMock = new Mock<IDatabase>();
        databaseMock
            .Setup(db =>
                db.StringSetAsync(
                    It.IsAny<RedisKey>(),
                    It.IsAny<RedisValue>(),
                    It.IsAny<Expiration>(),
                    It.IsAny<ValueCondition>(),
                    It.IsAny<CommandFlags>()
                )
            )
            .Callback<RedisKey, RedisValue, Expiration, ValueCondition, CommandFlags>(
                (_, val, expiry, _, _) =>
                {
                    storedBytes = (byte[]?)val;
                    onExpiration?.Invoke(expiry);
                }
            )
            .ReturnsAsync(true);
        databaseMock
            .Setup(db => db.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(() => storedBytes is null ? RedisValue.Null : (RedisValue)storedBytes);

        var redisMock = new Mock<IConnectionMultiplexer>();
        redisMock
            .Setup(r => r.GetDatabase(It.IsAny<int>(), It.IsAny<object>()))
            .Returns(databaseMock.Object);

        return new(Mock.Of<ILogger<BasketRepository>>(), redisMock.Object);
    }

    [Test]
    public async Task GivenBasketWithItems_WhenCreatingAndGettingBasket_ThenShouldPreserveIdAndItems()
    {
        // Arrange
        var customerId = Guid.CreateVersion7().ToString();
        var bookId1 = Guid.CreateVersion7().ToString();
        var bookId2 = Guid.CreateVersion7().ToString();
        var basket = new CustomerBasket(customerId, [new(bookId1, 2), new(bookId2, 5)]);
        var repository = CreateRepository();

        // Act
        var result = await repository.CreateOrUpdateBasketAsync(basket);

        // Assert
        result.ShouldNotBeNull();
        ((string)result.Id).ShouldBe(customerId);
        result.Items.Count.ShouldBe(2);
        result.Items.ShouldContain(i => i.Id == bookId1 && i.Quantity == 2);
        result.Items.ShouldContain(i => i.Id == bookId2 && i.Quantity == 5);
    }

    [Test]
    public async Task GivenEmptiedBasket_WhenCreatingAndGettingBasket_ThenShouldRoundTripWithEmptyItems()
    {
        // Arrange
        var customerId = Guid.CreateVersion7().ToString();
        var basket = new CustomerBasket(customerId, [new(Guid.CreateVersion7().ToString(), 1)]);
        basket.Update([]);
        Expiration? capturedExpiration = null;
        var repository = CreateRepository(expiry => capturedExpiration = expiry);

        // Act
        var result = await repository.CreateOrUpdateBasketAsync(basket);

        // Assert
        result.ShouldNotBeNull();
        ((string)result.Id).ShouldBe(customerId);
        result.Items.ShouldBeEmpty();
        capturedExpiration.ShouldBe((Expiration)TimeSpan.FromDays(30));
    }
}
