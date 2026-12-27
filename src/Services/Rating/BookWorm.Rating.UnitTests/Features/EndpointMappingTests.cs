using BookWorm.Rating.Features.Feedback.Create;
using BookWorm.Testing.Endpoints;

namespace BookWorm.Rating.UnitTests.Features;

public sealed class EndpointMappingTests
{
    [Test]
    public void GivenRatingEndpoints_WhenMappingEndpoints_ThenShouldRegisterRouteEndpoints()
    {
        EndpointMappingTestHelper.AssertAllEndpointsMap(typeof(CreateFeedbackEndpoint).Assembly);
    }
}
