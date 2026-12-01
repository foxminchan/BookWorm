using ArchUnitNET.TUnit;
using BookWorm.ArchTests.Abstractions;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace BookWorm.ArchTests.Dependencies;

public sealed class CyclicDependencyTests : ArchUnitBaseTest
{
    private static readonly string[] _serviceNames =
    [
        nameof(Basket),
        nameof(Catalog),
        nameof(Chat),
        nameof(Finance),
        nameof(Notification),
        nameof(Ordering),
        nameof(Rating),
        nameof(Scheduler),
    ];

    public static IEnumerable<string> ServiceNames()
    {
        return _serviceNames;
    }

    [Test]
    [MethodDataSource(nameof(ServiceNames))]
    public void GivenService_WhenCheckingDependencies_ThenShouldNotDependOnOtherServices(
        string serviceName
    )
    {
        var serviceTypes = GetServiceTypes(serviceName);
        var otherServices = _serviceNames.Where(s => s != serviceName).ToArray();

        var rule = Types()
            .That()
            .Are(serviceTypes)
            .Should()
            .NotDependOnAnyTypesThat()
            .Are(GetServiceTypes(otherServices[0]));

        for (var i = 1; i < otherServices.Length; i++)
        {
            rule = rule.OrShould().NotDependOnAnyTypesThat().Are(GetServiceTypes(otherServices[i]));
        }

        rule.Because(
                $"{serviceName} service should be independent and not directly depend on other services."
            )
            .Check(Architecture);
    }

    [Test]
    [Arguments(nameof(Chassis))]
    [Arguments("Chassis.AI")]
    [Arguments("Chassis.Data")]
    [Arguments("Chassis.Endpoints")]
    [Arguments("Chassis.EventBus")]
    [Arguments("Chassis.Http")]
    [Arguments("Chassis.Security")]
    [Arguments(nameof(Constants))]
    [Arguments(nameof(SharedKernel))]
    public void GivenBuildingBlock_WhenCheckingDependencies_ThenShouldNotDependOnServices(
        string buildingBlockName
    )
    {
        var buildingBlockTypes = GetServiceTypes(buildingBlockName);

        var rule = Types()
            .That()
            .Are(buildingBlockTypes)
            .Should()
            .NotDependOnAnyTypesThat()
            .Are(GetServiceTypes(_serviceNames[0]));

        for (var i = 1; i < _serviceNames.Length; i++)
        {
            rule = rule.OrShould().NotDependOnAnyTypesThat().Are(GetServiceTypes(_serviceNames[i]));
        }

        rule.Because(
                $"{buildingBlockName} should be independent and not depend on specific services."
            )
            .Check(Architecture);
    }

    [Test]
    [Arguments(nameof(Finance))]
    [Arguments(nameof(Notification))]
    [Arguments(nameof(Scheduler))]
    public void GivenNonSecurityService_WhenCheckingDependencies_ThenShouldNotDependOnChassisSecurity(
        string serviceName
    )
    {
        Types()
            .That()
            .Are(GetServiceTypes(serviceName))
            .Should()
            .NotDependOnAnyTypesThat()
            .Are(ChassisSecurityServiceTypes)
            .Because($"{serviceName} does not use BookWorm.Chassis.Security.")
            .Check(Architecture);
    }

    [Test]
    [Arguments(nameof(Basket))]
    [Arguments(nameof(Finance))]
    [Arguments(nameof(Notification))]
    [Arguments(nameof(Ordering))]
    [Arguments(nameof(Scheduler))]
    public void GivenNonAIService_WhenCheckingDependencies_ThenShouldNotDependOnChassisAI(
        string serviceName
    )
    {
        Types()
            .That()
            .Are(GetServiceTypes(serviceName))
            .Should()
            .NotDependOnAnyTypesThat()
            .Are(ChassisAIServiceTypes)
            .Because($"{serviceName} does not use BookWorm.Chassis.AI.")
            .Check(Architecture);
    }

    [Test]
    [Arguments(nameof(Chat))]
    [Arguments(nameof(McpTools))]
    public void GivenNonEventBusService_WhenCheckingDependencies_ThenShouldNotDependOnChassisEventBus(
        string serviceName
    )
    {
        Types()
            .That()
            .Are(GetServiceTypes(serviceName))
            .Should()
            .NotDependOnAnyTypesThat()
            .Are(ChassisEventBusServiceTypes)
            .Because($"{serviceName} does not use BookWorm.Chassis.EventBus.")
            .Check(Architecture);
    }

    [Test]
    [Arguments(nameof(Basket))]
    [Arguments(nameof(Chat))]
    [Arguments(nameof(Finance))]
    [Arguments(nameof(McpTools))]
    [Arguments(nameof(Notification))]
    [Arguments(nameof(Scheduler))]
    public void GivenNonDataService_WhenCheckingDependencies_ThenShouldNotDependOnChassisData(
        string serviceName
    )
    {
        Types()
            .That()
            .Are(GetServiceTypes(serviceName))
            .Should()
            .NotDependOnAnyTypesThat()
            .Are(ChassisDataServiceTypes)
            .Because($"{serviceName} does not use BookWorm.Chassis.Data.")
            .Check(Architecture);
    }

    [Test]
    [Arguments(nameof(Chat))]
    [Arguments(nameof(Finance))]
    [Arguments(nameof(Notification))]
    [Arguments(nameof(Rating))]
    [Arguments(nameof(Scheduler))]
    public void GivenNonHttpService_WhenCheckingDependencies_ThenShouldNotDependOnChassisHttp(
        string serviceName
    )
    {
        Types()
            .That()
            .Are(GetServiceTypes(serviceName))
            .Should()
            .NotDependOnAnyTypesThat()
            .Are(ChassisHttpServiceTypes)
            .Because($"{serviceName} does not use BookWorm.Chassis.Http.")
            .Check(Architecture);
    }

    [Test]
    [Arguments(nameof(Finance))]
    [Arguments(nameof(McpTools))]
    [Arguments(nameof(Notification))]
    [Arguments(nameof(Scheduler))]
    public void GivenNonEndpointsService_WhenCheckingDependencies_ThenShouldNotDependOnChassisEndpoints(
        string serviceName
    )
    {
        Types()
            .That()
            .Are(GetServiceTypes(serviceName))
            .Should()
            .NotDependOnAnyTypesThat()
            .Are(ChassisEndpointsServiceTypes)
            .Because($"{serviceName} does not use BookWorm.Chassis.Endpoints.")
            .Check(Architecture);
    }
}
