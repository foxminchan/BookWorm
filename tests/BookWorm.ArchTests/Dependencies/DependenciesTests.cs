using ArchUnitNET.TUnit;
using BookWorm.ArchTests.Abstractions;
using BookWorm.Chassis.Endpoints;
using BookWorm.Contracts;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace BookWorm.ArchTests.Dependencies;

public sealed class DependenciesTests : ArchUnitBaseTest
{
    private const string ExtensionNamespace = $"{nameof(BookWorm)}.*.Extensions";
    private const string FeatureNamespace = $"{nameof(BookWorm)}.*.Features.*";
    private const string IntegrationNamespace = $"{nameof(BookWorm)}.Contracts";
    private const string InfrastructureNamespace = $"{nameof(BookWorm)}.*.Infrastructure.*";

    [Test]
    public void GivenCommands_WhenCommandHandler_ThenShouldNotHaveListOrGet()
    {
        Types()
            .That()
            .ResideInNamespaceMatching(FeatureNamespace)
            .And()
            .HaveNameEndingWith("Command")
            .Should()
            .NotHaveNameContaining("List")
            .AndShould()
            .NotHaveNameContaining("Get")
            .AndShould()
            .ImplementInterface(typeof(IBaseCommand))
            .Because("Commands mutate state; queries read it.")
            .Check(Architecture);
    }

    [Test]
    public void GivenQueries_WhenQueryHandler_ThenShouldContainListOrGetOrVisualizeOrSummarizeOrExport()
    {
        var queryTypes = Types()
            .That()
            .ResideInNamespaceMatching(FeatureNamespace)
            .And()
            .HaveNameEndingWith("Query");

        queryTypes
            .Should()
            .HaveNameContaining("List")
            .OrShould()
            .HaveNameContaining("Get")
            .OrShould()
            .HaveNameContaining("Visualize")
            .OrShould()
            .HaveNameContaining("Summarize")
            .OrShould()
            .HaveNameContaining("Export")
            .Because("Queries read state; commands mutate it.")
            .Check(Architecture);

        queryTypes
            .Should()
            .ImplementInterface(typeof(IQuery<>))
            .OrShould()
            .ImplementInterface(typeof(IStreamQuery<>))
            .Because("Query types should implement IQuery<T> or IStreamQuery<T>.")
            .Check(Architecture);
    }

    [Test]
    public void GivenEndpoints_WhenChecking_ThenShouldImplementIEndpoint()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(FeatureNamespace)
            .And()
            .HaveNameEndingWith("Endpoint")
            .Should()
            .ImplementInterface(typeof(IEndpoint))
            .Because(
                $"""
                Endpoint classes must implement {nameof(IEndpoint)}
                so route registration discovers them.
                """
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenValidators_WhenChecking_ThenShouldImplementIValidator()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(FeatureNamespace)
            .And()
            .HaveNameEndingWith("Validator")
            .Should()
            .ImplementInterface(typeof(IValidator<>))
            .Because(
                $"""
                Validator classes must implement {nameof(IValidator)}
                so FluentValidation registers them.
                """
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenIntegrationEvents_WhenChecking_ThenShouldImplementIIntegrationEvent()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(IntegrationNamespace)
            .And()
            .HaveNameEndingWith("IntegrationEvent")
            .Should()
            .BeRecord()
            .AndShould()
            .BeSealed()
            .AndShould()
            .NotImplementInterface(typeof(ICommand))
            .AndShould()
            .NotImplementInterface(typeof(IQuery<>))
            .AndShould()
            .NotImplementInterface(typeof(IEndpoint))
            .AndShould()
            .NotImplementInterface(typeof(IValidator<>))
            .AndShould()
            .ImplementInterface(typeof(IIntegrationEvent))
            .Because(
                $"""
                Integration events must implement {nameof(IIntegrationEvent)}
                to satisfy the messaging contract.
                """
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenRepositories_WhenChecking_ThenShouldNotImplementIQueryOrICommand()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(InfrastructureNamespace)
            .And()
            .HaveNameEndingWith("Repository")
            .Should()
            .NotImplementInterface(typeof(IQuery<>))
            .AndShould()
            .NotImplementInterface(typeof(ICommand))
            .AndShould()
            .NotImplementInterface(typeof(ICommand<>))
            .Because(
                $"""
                Repositories handle persistence,
                not Mediator requests ({nameof(IQuery<>)} or {nameof(ICommand)}).
                """
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenExtensions_WhenChecking_ThenShouldBeInternal()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(ExtensionNamespace)
            .And()
            .DoNotResideInNamespaceMatching(
                $"{nameof(BookWorm)}.(Chassis|Constants|SharedKernel).*"
            )
            .And()
            .HaveNameEndingWith("Extensions")
            .Should()
            .BeInternal()
            .Because(
                "Extension classes should be internal to prevent exposure outside the service boundary."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenExtensions_WhenChecking_ThenShouldBeStatic()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(ExtensionNamespace)
            .And()
            .DoNotResideInNamespaceMatching(
                $"{nameof(BookWorm)}.(Chassis|Constants|SharedKernel).*"
            )
            .And()
            .HaveNameEndingWith("Extensions")
            .Should()
            .BeAbstract()
            .AndShould()
            .BeSealed()
            .Because(
                "Extension classes should be static (abstract sealed in IL) to enforce they only contain extension methods."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenEntityConfigurations_WhenChecking_ThenShouldImplementIEntityTypeConfiguration()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching($"{InfrastructureNamespace}")
            .And()
            .HaveNameEndingWith("Configuration")
            .And()
            .DoNotResideInNamespaceMatching($"{nameof(BookWorm)}.*.Infrastructure.Migrations")
            .And()
            .DoNotResideInAssembly(FinanceAssembly)
            .Should()
            .BeInternal()
            .AndShould()
            .ImplementInterface(typeof(IEntityTypeConfiguration<>))
            .Because(
                "Entity configurations must implement IEntityTypeConfiguration<T> so EF Core applies them."
            )
            .Check(Architecture);
    }
}
