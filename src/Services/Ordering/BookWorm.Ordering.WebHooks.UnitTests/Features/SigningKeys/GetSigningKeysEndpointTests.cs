using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Features.SigningKeys;
using BookWorm.Ordering.WebHooks.Features.SigningKeys.Get;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.SigningKeys;

public sealed class GetSigningKeysEndpointTests
{
    private readonly GetSigningKeysEndpoint _endpoint = new();
    private readonly Mock<ISender> _senderMock = new();

    [Test]
    public async Task GivenRequest_WhenHandlingGetSigningKeys_ThenShouldSendQueryAndReturnOk()
    {
        // Arrange
        var expectedResult = new WebhookSigningKeysDto(
            WebhookSigningMode.Dual,
            "v1 v2a",
            ["whpk_test"],
            "2026-q4"
        );

        _senderMock
            .Setup(x => x.Send(It.IsAny<GetSigningKeysQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        // Act
        var result = await _endpoint.HandleAsync(_senderMock.Object, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<Ok<WebhookSigningKeysDto>>();
        result.Value.ShouldBe(expectedResult);
        _senderMock.Verify(
            s => s.Send(It.IsAny<GetSigningKeysQuery>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }
}
