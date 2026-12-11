using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Utilities.Guards;
using BookWorm.Ordering.Extensions;

namespace BookWorm.Ordering.Features.Buyers.UpdateAddress;

[Transactional]
public sealed record UpdateAddressCommand(
    [property: PIIData] string Street,
    [property: PIIData] string City,
    [property: PIIData] string Province
) : ICommand<BuyerDto>;

internal sealed class UpdateAddressHandler(
    IBuyerRepository repository,
    ClaimsPrincipal claimsPrincipal
) : ICommandHandler<UpdateAddressCommand, BuyerDto>
{
    public async ValueTask<BuyerDto> Handle(
        UpdateAddressCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal[ClaimTypes.NameIdentifier].ToBuyerId();

        var buyer = await repository.GetByIdForUpdateAsync((Guid)userId, cancellationToken);

        Guard.Against.NotFound(buyer, (Guid)userId);

        buyer.UpdateAddress(request.Street, request.City, request.Province);

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return buyer.ToBuyerDto();
    }
}
