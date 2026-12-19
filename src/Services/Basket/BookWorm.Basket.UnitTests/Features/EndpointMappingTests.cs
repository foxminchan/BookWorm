using BookWorm.Basket.Features.Create;
using BookWorm.Testing.Endpoints;

namespace BookWorm.Basket.UnitTests.Features;

public sealed class EndpointMappingTests
{
    [Test]
    public void GivenBasketEndpoints_WhenMappingEndpoints_ThenShouldRegisterRouteEndpoints()
    {
        EndpointMappingTestHelper.AssertAllEndpointsMap(typeof(CreateBasketEndpoint).Assembly);
    }
}
