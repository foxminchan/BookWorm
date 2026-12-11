using System.ComponentModel.DataAnnotations;

namespace BookWorm.Ordering.Infrastructure.Idempotency;

internal sealed record ClientRequest
{
    public string Id { get; init; } = string.Empty;

    [Required]
    public string Name { get; init; } = string.Empty;

    public DateTime Time { get; init; } = DateTime.UtcNow;
}
