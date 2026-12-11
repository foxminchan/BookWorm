using Refit;

namespace BookWorm.Chassis.AI.Presidio.Clients;

internal interface IPresidioAnonymizer
{
    [Post("/anonymize")]
    Task<AnonymizerResponse> AnonymizeAsync(
        [Body] AnonymizerRequest request,
        CancellationToken cancellationToken = default
    );
}
