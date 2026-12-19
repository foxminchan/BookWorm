using System.Runtime.CompilerServices;
using BookWorm.Testing;

namespace BookWorm.Rating.ContractTests;

public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize()
    {
        OtelTestHelper.RegisterActivityListener();
    }
}
