namespace BookWorm.Ordering.Features.Buyers.UpdateAddress;

internal sealed class UpdateAddressEndpoint : IEndpoint<Ok<BuyerDto>, UpdateAddressCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPatch(
                BuyerConstants.AddressRoute,
                async (
                    UpdateAddressCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .ProducesPatch<BuyerDto>()
            .WithTags(BuyerConstants.Tag)
            .WithName(nameof(UpdateAddressEndpoint))
            .WithSummary("Update Buyer Address")
            .WithDescription("Update the current buyer's address")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Customer)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<BuyerDto>> HandleAsync(
        UpdateAddressCommand command,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var buyer = await sender.Send(command, cancellationToken);

        return TypedResults.Ok(buyer);
    }
}
