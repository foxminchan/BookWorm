using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.Finance.Domain.AggregatesModel.OrderAggregate;

public readonly record struct CustomerContact(string? FullName, string? Email) : IValueObject
{
    public string? FullName { get; } = string.IsNullOrWhiteSpace(FullName) ? null : FullName.Trim();

    public string? Email { get; } = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim();

    public bool CanNotify =>
        !string.IsNullOrWhiteSpace(FullName) && !string.IsNullOrWhiteSpace(Email);

    public CustomerContact WithEmail(string? email)
    {
        return new(FullName, email);
    }
}
