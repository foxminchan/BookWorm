using System.CodeDom.Compiler;
using System.Reflection;
using System.Runtime.CompilerServices;
using BookWorm.ArchTests.Abstractions;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Contracts;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace BookWorm.ArchTests.Domain;

public sealed class TypeDesignTests : ArchUnitBaseTest
{
    private static readonly Assembly[] _solutionAssemblies =
    [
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
        SharedKernelAssembly,
    ];

    [Test]
    public async Task GivenStructs_WhenCheckingTypeDesign_ThenShouldBeReadOnly()
    {
        var nonReadOnlyStructs = _solutionAssemblies
            .SelectMany(GetLoadableTypes)
            .Where(t =>
                t is { IsValueType: true, IsEnum: false }
                && !IsCompilerOrSourceGenerated(t)
                && t.GetCustomAttributes(false).All(a => a.GetType().Name != "UnionAttribute")
                && !t.IsDefined(typeof(IsReadOnlyAttribute), false)
            )
            .Select(t => t.FullName ?? t.Name)
            .ToArray();

        await Assert
            .That(nonReadOnlyStructs)
            .IsEmpty()
            .Because(
                "All structs in solution assemblies should be declared readonly to prevent defensive copies."
            );
    }

    [Test]
    public async Task GivenConcreteClasses_WhenCheckingTypeDesign_ThenShouldBeSealed()
    {
        var unsealedClasses = _solutionAssemblies
            .SelectMany(GetLoadableTypes)
            .Where(t =>
                t is { IsClass: true, IsAbstract: false, IsSealed: false, IsNestedPrivate: false }
                && !IsCompilerOrSourceGenerated(t)
                && !t.IsDefined(typeof(DbContextAttribute), false)
                && !IsAllowedUnsealed(t)
            )
            .Select(t => t.FullName ?? t.Name)
            .ToArray();

        await Assert
            .That(unsealedClasses)
            .IsEmpty()
            .Because(
                "All concrete classes not explicitly designed for inheritance should be sealed."
            );
    }

    [Test]
    public async Task GivenIntegrationEvents_WhenCheckingProperties_ThenShouldBeImmutable()
    {
        var integrationEvents = _solutionAssemblies
            .SelectMany(GetLoadableTypes)
            .Where(t =>
                typeof(IIntegrationEvent).IsAssignableFrom(t)
                && t is { IsAbstract: false, IsInterface: false }
            );

        foreach (var eventType in integrationEvents)
        {
            foreach (
                var prop in eventType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            )
            {
                if (prop.SetMethod is not { IsPublic: true } setter)
                {
                    continue;
                }

                var isInitOnly = setter
                    .ReturnParameter.GetRequiredCustomModifiers()
                    .Contains(typeof(IsExternalInit));
                await Assert
                    .That(isInitOnly)
                    .IsTrue()
                    .Because($"{eventType.Name}.{prop.Name} must be init-only or read-only.");
            }
        }
    }

    private static bool IsCompilerOrSourceGenerated(Type type)
    {
        if (
            type.IsDefined(typeof(CompilerGeneratedAttribute), false)
            || type.IsDefined(typeof(GeneratedCodeAttribute), false)
        )
        {
            return true;
        }

        if (
            type.Name.StartsWith('<')
            || type.Name.Contains("PrivateImplementationDetails", StringComparison.Ordinal)
            || (
                type.DeclaringType is { } declaringType
                && IsCompilerOrSourceGenerated(declaringType)
            )
        )
        {
            return true;
        }

        if (
            type.Name == "Program"
            || type.Name.Contains("VogenTypesFactory", StringComparison.Ordinal)
            || type.Name.EndsWith("SystemTextJsonConverter", StringComparison.Ordinal)
            || type.Name.EndsWith("EfCoreValueConverter", StringComparison.Ordinal)
            || type.Name.EndsWith("EfCoreValueComparer", StringComparison.Ordinal)
        )
        {
            return true;
        }

        return type.FullName?.Contains(".Grpc.Services.", StringComparison.Ordinal) == true
            && (
                type.Name.EndsWith("Client", StringComparison.Ordinal)
                || type.Name.EndsWith("Base", StringComparison.Ordinal)
            );
    }

    private static bool IsAllowedUnsealed(Type type)
    {
        if (!type.IsGenericType)
        {
            return type.BaseType?.Name == "ModelSnapshot";
        }

        var definition = type.GetGenericTypeDefinition();
        if (
            definition == typeof(Specification<>)
            || definition.FullName
                == "BookWorm.Chassis.Data.Specification.Builders.SpecificationBuilder`1"
        )
        {
            return true;
        }

        // EF Core ModelSnapshot classes inherit ModelSnapshot and are generated as partial classes
        return type.BaseType?.Name == "ModelSnapshot";
    }

    private static Type[] GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return [.. ex.Types.OfType<Type>()];
        }
    }
}
