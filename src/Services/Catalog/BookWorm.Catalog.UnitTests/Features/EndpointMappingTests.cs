using BookWorm.Catalog.Features.Authors.Create;
using BookWorm.Testing.Endpoints;

namespace BookWorm.Catalog.UnitTests.Features;

public sealed class EndpointMappingTests
{
    [Test]
    public void GivenCatalogEndpoints_WhenMappingEndpoints_ThenShouldRegisterRouteEndpoints()
    {
        EndpointMappingTestHelper.AssertAllEndpointsMap(typeof(CreateAuthorEndpoint).Assembly);
    }
}
