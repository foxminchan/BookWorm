using BookWorm.Testing.Pact;

namespace BookWorm.Ordering.WebHooks.ContractTests;

internal static class PactTests
{
    internal static PactTestHelper Helper { get; } = new(PactMessageSerializationContext.Default);
}
