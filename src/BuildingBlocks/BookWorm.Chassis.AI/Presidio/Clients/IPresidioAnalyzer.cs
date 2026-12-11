using Refit;

namespace BookWorm.Chassis.AI.Presidio.Clients;

internal interface IPresidioAnalyzer
{
    [Post("/analyze")]
    Task<AnalyzerResponse[]> AnalyzeAsync(
        [Body] AnalyzerRequest request,
        CancellationToken cancellationToken = default
    );
}
