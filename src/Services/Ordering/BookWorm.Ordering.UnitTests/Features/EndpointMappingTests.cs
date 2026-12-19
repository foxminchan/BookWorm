using BookWorm.Ordering.Features.Buyers.Create;
using BookWorm.Testing.Endpoints;

namespace BookWorm.Ordering.UnitTests.Features;

public sealed class EndpointMappingTests
{
    [Test]
    public void GivenOrderingEndpoints_WhenMappingEndpoints_ThenShouldRegisterRouteEndpoints()
    {
        EndpointMappingTestHelper.AssertAllEndpointsMap(typeof(CreateBuyerEndpoint).Assembly);
    }
}
