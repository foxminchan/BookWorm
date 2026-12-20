namespace BookWorm.Ordering;

[ExcludeFromCodeCoverage]
internal static class OrderingDescriptions
{
    public const string AdminOnlyOtherUsersData =
        $"Only '{Authorization.Roles.Admin}' role can retrieve other users' data";
}
