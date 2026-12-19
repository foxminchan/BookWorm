using System.Runtime.CompilerServices;
using BookWorm.Testing;

namespace BookWorm.Catalog.ContractTests;

public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize()
    {
        OtelTestHelper.RegisterActivityListener();
    }
}
