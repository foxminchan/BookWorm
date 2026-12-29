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
            OrderingWebHooksAssembly,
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

    private static readonly IObjectProvider<IType> _basketServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(BasketAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Basket));

    private static readonly IObjectProvider<IType> _catalogServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(CatalogAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Catalog));

    private static readonly IObjectProvider<IType> _chatServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(ChatAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Chat));

    private static readonly IObjectProvider<IType> _financeServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(FinanceAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Finance));

    private static readonly IObjectProvider<IType> _notificationServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(NotificationAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Notification));

    private static readonly IObjectProvider<IType> _orderingServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(OrderingAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Ordering));

    private static readonly IObjectProvider<IType> _orderingWebHooksServiceTypes =
        ArchRuleDefinition
            .Types()
            .That()
            .ResideInAssembly(OrderingWebHooksAssembly)
            .And()
            .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
            .As("Ordering.WebHooks");

    private static readonly IObjectProvider<IType> _ratingServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(RatingAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Rating));

    private static readonly IObjectProvider<IType> _schedulerServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(SchedulerAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(Scheduler));

    private static readonly IObjectProvider<IType> _mcpToolsServiceTypes = ArchRuleDefinition
        .Types()
        .That()
        .ResideInAssembly(McpToolsAssembly)
        .And()
        .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
        .As(nameof(McpTools));

    private static readonly IObjectProvider<IType> _chassisServiceTypes = ArchRuleDefinition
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

    private static readonly IObjectProvider<IType> _constantsServiceTypes = ArchRuleDefinition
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

    private static readonly IObjectProvider<IType> _sharedKernelServiceTypes = ArchRuleDefinition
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
            nameof(Basket) => _basketServiceTypes,
            nameof(Catalog) => _catalogServiceTypes,
            nameof(Chat) => _chatServiceTypes,
            nameof(Finance) => _financeServiceTypes,
            nameof(Notification) => _notificationServiceTypes,
            nameof(Ordering) => _orderingServiceTypes,
            "Ordering.WebHooks" => _orderingWebHooksServiceTypes,
            nameof(Rating) => _ratingServiceTypes,
            nameof(Scheduler) => _schedulerServiceTypes,
            nameof(McpTools) => _mcpToolsServiceTypes,
            nameof(Chassis) => _chassisServiceTypes,
            "Chassis.AI" => ChassisAIServiceTypes,
            "Chassis.Data" => ChassisDataServiceTypes,
            "Chassis.Endpoints" => ChassisEndpointsServiceTypes,
            "Chassis.EventBus" => ChassisEventBusServiceTypes,
            "Chassis.Http" => ChassisHttpServiceTypes,
            "Chassis.Security" => ChassisSecurityServiceTypes,
            nameof(Constants) => _constantsServiceTypes,
            nameof(Contracts) => ContractsServiceTypes,
            nameof(SharedKernel) => _sharedKernelServiceTypes,
            _ => throw new ArgumentException($"Unknown service: {serviceName}"),
        };
    }
}
