using BookWorm.Notification.Domain.Models;
using BookWorm.Notification.Infrastructure.Render;

namespace BookWorm.Notification.UnitTests.Infrastructure;

public sealed class MjmlTemplateRendererTests
{
    private const string OrderTemplateName = "Orders/OrderEmail";
    private readonly MjmlTemplateRenderer _renderer = new();

    [Test]
    public async Task GivenValidOrder_WhenRendered_ThenShouldProduceHtmlWithOrderDetails()
    {
        // Arrange
        var orderId = OrderId.From(Guid.CreateVersion7());
        var order = new Order(orderId, "Jane Doe", 42.50m, Status.New)
        {
            CreatedAt = new(2026, 11, 29),
        };

        // Act
        var html = await _renderer.RenderAsync(order, OrderTemplateName);

        // Assert
        await Assert.That(html).Contains("Hello Jane Doe,");
        await Assert.That(html).Contains(orderId.ToString());
        await Assert.That(html).Contains("New");
    }

    [Test]
    public async Task GivenMjmlAndHtmlInjectionInFullName_WhenRendered_ThenShouldEncodeMarkupInsteadOfInjecting()
    {
        // Arrange
        const string payload =
            "</mj-text><mj-button href=\"https://evil.example/phish\">Reset Password</mj-button><mj-text><script>alert(1)</script>";
        var order = new Order(
            OrderId.From(Guid.CreateVersion7()),
            payload,
            19.99m,
            Status.Completed
        );

        // Act
        var html = await _renderer.RenderAsync(order, OrderTemplateName);

        // Assert
        await Assert.That(html).DoesNotContain("href=\"https://evil.example/phish\"");
        await Assert.That(html).DoesNotContain("<script>alert(1)</script>");
        await Assert.That(html).Contains("&lt;/mj-text&gt;");
        await Assert.That(html).Contains("&lt;mj-button");
        await Assert.That(html).Contains("&lt;script&gt;alert(1)&lt;/script&gt;");
    }

    [Test]
    [Arguments("Barnes & Noble", "Barnes &amp; Noble")]
    [Arguments("A < B & C > D", "A &lt; B &amp; C &gt; D")]
    [Arguments("O'Reilly & \"Sons\" <VIP>", "O&#39;Reilly &amp; &quot;Sons&quot; &lt;VIP&gt;")]
    public async Task GivenUnescapedXmlCharactersInFullName_WhenRendered_ThenShouldSucceedAndEncode(
        string fullName,
        string expectedEncoded
    )
    {
        // Arrange
        var order = new Order(OrderId.From(Guid.CreateVersion7()), fullName, 99.00m, Status.New);

        // Act
        var html = await _renderer.RenderAsync(order, OrderTemplateName);

        // Assert
        await Assert.That(html).Contains(expectedEncoded);
    }
}
