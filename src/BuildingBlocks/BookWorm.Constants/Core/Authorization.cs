namespace BookWorm.Constants.Core;

public static class Authorization
{
    public static class Roles
    {
        public const string Admin = "admin";
        public const string BusinessUser = "business_user";
        public const string Customer = "customer";
    }

    public static class Policies
    {
        public const string AdminRead = $"{Roles.Admin}_{Actions.Read}";
        public const string AdminWrite = $"{Roles.Admin}_{Actions.Write}";
        public const string BusinessUserRead = $"{Roles.BusinessUser}_{Actions.Read}";
        public const string BusinessUserWrite = $"{Roles.BusinessUser}_{Actions.Write}";
        public const string CustomerRead = $"{Roles.Customer}_{Actions.Read}";
        public const string CustomerWrite = $"{Roles.Customer}_{Actions.Write}";
        public const string Read = Actions.Read;
        public const string Write = Actions.Write;
    }

    public static class Actions
    {
        public const string Read = "read";
        public const string Write = "write";
    }
}
