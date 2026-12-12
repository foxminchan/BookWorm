namespace BookWorm.Contracts;

public interface IIntegrationEvent
{
    Guid Id { get; init; }

    DateTime CreationDate { get; init; }
}
