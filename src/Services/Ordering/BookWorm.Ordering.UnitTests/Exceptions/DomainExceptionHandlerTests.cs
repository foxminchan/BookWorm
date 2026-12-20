using System.Text.Json;
using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Ordering.UnitTests.Exceptions;

public sealed class DomainExceptionHandlerTests
{
    private static ServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddProblemDetails();
        services.AddDomainExceptionHandler();
        return services.BuildServiceProvider();
    }

    [Test]
    public async Task GivenNonDomainException_WhenHandlingException_ThenShouldReturnFalse()
    {
        // Arrange
        await using var provider = CreateServiceProvider();
        var handler = provider.GetRequiredService<IExceptionHandler>();
        var context = new DefaultHttpContext();
        var exception = new InvalidOperationException("Not a domain exception.");

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        handled.ShouldBeFalse();
    }

    [Test]
    public async Task GivenDomainException_WhenHandlingException_ThenShouldReturnTrueWithUnprocessableEntityProblemDetails()
    {
        // Arrange
        await using var provider = CreateServiceProvider();
        var handler = provider.GetRequiredService<IExceptionHandler>();
        var context = new DefaultHttpContext
        {
            Response = { Body = new MemoryStream() },
            RequestServices = provider,
        };

        var exception = new OrderingDomainException("Cannot create an order from an empty basket.");

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        handled.ShouldBeTrue();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status422UnprocessableEntity);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var problemDetails = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            context.Response.Body
        );
        problemDetails.ShouldNotBeNull();
        problemDetails.Status.ShouldBe(StatusCodes.Status422UnprocessableEntity);
        problemDetails.Title.ShouldBe("A domain rule violation occurred.");
        problemDetails.Detail.ShouldBe("Cannot create an order from an empty basket.");
    }

    [Test]
    public void GivenServiceCollection_WhenAddingDomainExceptionHandler_ThenShouldRegisterHandler()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddDomainExceptionHandler();

        // Assert
        services.ShouldContain(sd => sd.ServiceType == typeof(IExceptionHandler));
    }
}
