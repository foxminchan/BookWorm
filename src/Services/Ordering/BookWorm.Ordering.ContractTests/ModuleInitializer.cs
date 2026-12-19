using System.Runtime.CompilerServices;
using BookWorm.Testing;

namespace BookWorm.Ordering.ContractTests;

public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize()
    {
        OtelTestHelper.RegisterActivityListener();
    }
}
