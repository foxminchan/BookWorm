using BookWorm.Ordering.WebHooks.Features.Subscriptions;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Subscriptions;

public sealed class DomainToDtoMapperTests
{
    [Test]
    [Arguments("", "****")]
    [Arguments("abc", "****")]
    [Arguments("plain_1234", "****1234")]
    [Arguments("whsec_abcd", "whsec_****abcd")]
    public void GivenSecret_WhenMasking_ThenShouldReturnExpectedMaskedFormat(
        string secret,
        string expected
    )
    {
        // Act
        var masked = DomainToDtoMapper.MaskSecret(secret);

        // Assert
        masked.ShouldBe(expected);
    }
}
