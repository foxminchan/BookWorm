using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Rating.Extensions;

internal static class UserIdExtensions
{
    extension(string? userId)
    {
        public UserId ToUserId()
        {
            userId = Guard.Against.NotAuthenticated(userId);
            var parsedUserId = Guard.Against.InvalidGuid(userId, "Invalid User ID format.");

            return UserId.From(parsedUserId);
        }
    }
}
