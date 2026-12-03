namespace BookWorm.Chassis.EventBus;

public abstract record IntegrationEvent
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
