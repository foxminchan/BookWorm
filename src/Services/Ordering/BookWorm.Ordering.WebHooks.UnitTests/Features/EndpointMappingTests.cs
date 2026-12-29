using BookWorm.Ordering.WebHooks.Features.Subscriptions.Create;
using BookWorm.Testing.Endpoints;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features;

public sealed class EndpointMappingTests
{
    [Test]
    public void GivenWebHooksEndpoints_WhenMappingEndpoints_ThenShouldRegisterRouteEndpoints()
    {
        EndpointMappingTestHelper.AssertAllEndpointsMap(
            typeof(CreateSubscriptionEndpoint).Assembly
        );
    }
}
