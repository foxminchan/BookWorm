using System.Runtime.CompilerServices;
using BookWorm.Testing;

namespace BookWorm.Scheduler.ContractTests;

public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize()
    {
        OtelTestHelper.RegisterActivityListener();
    }
}
