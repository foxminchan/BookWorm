using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;

namespace BookWorm.ArchTests.Abstractions;

public closed class ArchUnitBaseTest : BaseTest
{
    protected static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            BasketAssembly,
            CatalogAssembly,
            ChatAssembly,
            FinanceAssembly,
            NotificationAssembly,
            OrderingAssembly,
            RatingAssembly,
            SchedulerAssembly,
            McpToolsAssembly,
            ChassisAssembly,
            ChassisAIAssembly,
            ChassisDataAssembly,
            ChassisEndpointsAssembly,
            ChassisEventBusAssembly,
            ChassisHttpAssembly,
            ChassisSecurityAssembly,
            ConstantsAssembly,
            ContractsAssembly,
            SharedKernelAssembly
        )
        .Build();

    protected static readonly IObjectProvider<IType> BasketServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(BasketAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Basket));

    protected static readonly IObjectProvider<IType> CatalogServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(CatalogAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Catalog));

    protected static readonly IObjectProvider<IType> ChatServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(ChatAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Chat));

    protected static readonly IObjectProvider<IType> FinanceServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(FinanceAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Finance));

    protected static readonly IObjectProvider<IType> NotificationServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(NotificationAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Notification));

    protected static readonly IObjectProvider<IType> OrderingServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(OrderingAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Ordering));

    protected static readonly IObjectProvider<IType> RatingServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(RatingAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Rating));

    protected static readonly IObjectProvider<IType> SchedulerServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(SchedulerAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Scheduler));

    protected static readonly IObjectProvider<IType> McpToolsServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(McpToolsAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(McpTools));

    protected static readonly IObjectProvider<IType> ChassisServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(ChassisAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Chassis));

    protected static readonly IObjectProvider<IType> ChassisAIServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(ChassisAIAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As("Chassis.AI");

    protected static readonly IObjectProvider<IType> ChassisDataServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(ChassisDataAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As("Chassis.Data");

    protected static readonly IObjectProvider<IType> ChassisEndpointsServiceTypes =
        ArchRuleDefinition
            .Types()
            .That()
            .ResideInAssembly(ChassisEndpointsAssembly)
            .And()
            .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
            .As("Chassis.Endpoints");

    protected static readonly IObjectProvider<IType> ChassisEventBusServiceTypes =
        ArchRuleDefinition
            .Types()
            .That()
            .ResideInAssembly(ChassisEventBusAssembly)
            .And()
            .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
            .As("Chassis.EventBus");

    protected static readonly IObjectProvider<IType> ChassisHttpServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(ChassisHttpAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As("Chassis.Http");

    protected static readonly IObjectProvider<IType> ChassisSecurityServiceTypes =
        ArchRuleDefinition
            .Types()
            .That()
            .ResideInAssembly(ChassisSecurityAssembly)
            .And()
            .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
            .As("Chassis.Security");

    protected static readonly IObjectProvider<IType> ConstantsServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(ConstantsAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Constants));

    protected static readonly IObjectProvider<IType> ContractsServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(ContractsAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Contracts));

    protected static readonly IObjectProvider<IType> SharedKernelServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(SharedKernelAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(SharedKernel));

    protected static IObjectProvider<IType> GetServiceTypes(string serviceName)
    {
        return serviceName switch
        {
            nameof(Basket) => BasketServiceTypes,
            nameof(Catalog) => CatalogServiceTypes,
            nameof(Chat) => ChatServiceTypes,
            nameof(Finance) => FinanceServiceTypes,
            nameof(Notification) => NotificationServiceTypes,
            nameof(Ordering) => OrderingServiceTypes,
            nameof(Rating) => RatingServiceTypes,
            nameof(Scheduler) => SchedulerServiceTypes,
            nameof(McpTools) => McpToolsServiceTypes,
            nameof(Chassis) => ChassisServiceTypes,
            "Chassis.AI" => ChassisAIServiceTypes,
            "Chassis.Data" => ChassisDataServiceTypes,
            "Chassis.Endpoints" => ChassisEndpointsServiceTypes,
            "Chassis.EventBus" => ChassisEventBusServiceTypes,
            "Chassis.Http" => ChassisHttpServiceTypes,
            "Chassis.Security" => ChassisSecurityServiceTypes,
            nameof(Constants) => ConstantsServiceTypes,
            nameof(Contracts) => ContractsServiceTypes,
            nameof(SharedKernel) => SharedKernelServiceTypes,
            _ => throw new ArgumentException($"Unknown service: {serviceName}"),
        };
    }
}
