using Microsoft.Identity.Abstractions;

namespace BookWorm.Chassis.Security.TokenExchange;

internal sealed class AgentTokenExchangeOptions
{
    internal string[] Scopes { get; set; } = [];

    internal string? AgentApplicationId { get; set; }

    internal bool IsAppOnly { get; set; }

    internal Action<AuthorizationHeaderProviderOptions>? ConfigureHeaderOptions { get; set; }
}
