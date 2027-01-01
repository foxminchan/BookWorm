using System.Collections.Immutable;
using System.Text.RegularExpressions;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using ArchUnitNET.TUnit;
using BookWorm.ArchTests.Abstractions;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace BookWorm.ArchTests.Dependencies;

public sealed class CyclicDependencyTests : ArchUnitBaseTest
{
    private static readonly ImmutableArray<string> _serviceNames =
    [
        nameof(Basket),
        nameof(Catalog),
        nameof(Chat),
        nameof(Finance),
        nameof(McpTools),
        nameof(Notification),
        nameof(Ordering),
        "Ordering.WebHooks",
        nameof(Rating),
        nameof(Scheduler),
    ];

    public static IReadOnlyList<string> ServiceNames()
    {
        return _serviceNames;
    }

    private static GivenTypesConjunctionWithDescription GetOwnedServiceTypes(string serviceName)
    {
        var escaped = Regex.Escape(serviceName);
        return Types()
            .That()
            .Are(GetServiceTypes(serviceName))
            .And()
            .ResideInNamespaceMatching($@"^{nameof(BookWorm)}\.{escaped}(\.|$)")
            .And()
            .DoNotResideInNamespaceMatching($@"^{nameof(BookWorm)}\..*\.Grpc\.Services")
            .As($"{serviceName} (owned)");
    }

    private static IObjectProvider<IType> GetOwnedBuildingBlockTypes(string buildingBlockName)
    {
        var escaped = Regex.Escape(buildingBlockName);
        return Types()
            .That()
            .Are(GetServiceTypes(buildingBlockName))
            .And()
            .ResideInNamespaceMatching($@"^{nameof(BookWorm)}\.{escaped}(\.|$)")
            .As($"{buildingBlockName} (owned)");
    }

    [Test]
    [MethodDataSource(nameof(ServiceNames))]
    public void GivenService_WhenCheckingDependencies_ThenShouldNotDependOnOtherServices(
        string serviceName
    )
    {
        var serviceTypes = GetOwnedServiceTypes(serviceName);
        var rule = (
            from otherService in _serviceNames
            where otherService != serviceName
            select GetOwnedServiceTypes(otherService)
        ).Aggregate<GivenTypesConjunctionWithDescription?, TypesShouldConjunction?>(
            null,
            (current, targetTypes) =>
                current is null
                    ? Types()
                        .That()
                        .Are(serviceTypes)
                        .Should()
                        .NotDependOnAnyTypesThat()
                        .Are(targetTypes)
                    : current.AndShould().NotDependOnAnyTypesThat().Are(targetTypes)
        );

        rule!
            .Because(
                $"""
                {serviceName} service should be independent
                and not directly depend on other services.
                """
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
    [Arguments(nameof(Contracts))]
    [Arguments(nameof(SharedKernel))]
    public void GivenBuildingBlock_WhenCheckingDependencies_ThenShouldNotDependOnServices(
        string buildingBlockName
    )
    {
        var buildingBlockTypes = GetOwnedBuildingBlockTypes(buildingBlockName);

        var rule = Types()
            .That()
            .Are(buildingBlockTypes)
            .Should()
            .NotDependOnAnyTypesThat()
            .Are(GetOwnedServiceTypes(_serviceNames[0]));

        for (var i = 1; i < _serviceNames.Length; i++)
        {
            rule = rule.AndShould()
                .NotDependOnAnyTypesThat()
                .Are(GetOwnedServiceTypes(_serviceNames[i]));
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
    [Arguments("Ordering.WebHooks")]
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
    [Arguments(nameof(Chat))]
    [Arguments(nameof(McpTools))]
    public void GivenNonEventBusService_WhenCheckingDependencies_ThenShouldNotDependOnContracts(
        string serviceName
    )
    {
        Types()
            .That()
            .Are(GetServiceTypes(serviceName))
            .Should()
            .NotDependOnAnyTypesThat()
            .Are(ContractsServiceTypes)
            .Because($"{serviceName} does not participate in integration messaging.")
            .Check(Architecture);
    }

    [Test]
    [Arguments($"{nameof(Wolverine)}.*")]
    [Arguments($"{nameof(BookWorm)}.Chassis.*")]
    public void GivenContracts_WhenCheckingDependencies_ThenShouldRemainPure(
        string namespacePattern
    )
    {
        Types()
            .That()
            .Are(ContractsServiceTypes)
            .Should()
            .NotDependOnAny(Types().That().ResideInNamespaceMatching(namespacePattern))
            .Because(
                "BookWorm.Contracts should remain a pure contract assembly free of transport or chassis dependencies."
            )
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
