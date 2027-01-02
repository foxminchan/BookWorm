using System.Collections.Concurrent;
using System.Reflection;
using AutoFixture.Kernel;

namespace BookWorm.Testing.AutoFixture;

public sealed class VogenSpecimenBuilder : ISpecimenBuilder
{
    private static readonly ConcurrentDictionary<
        Type,
        (MethodInfo FromMethod, Type ValueType)?
    > _cache = new();

    public object Create(object request, ISpecimenContext context)
    {
        if (request is not Type type)
        {
            return NoSpecimen.Instance;
        }

        var metadata = _cache.GetOrAdd(type, ResolveVogenMetadata);
        if (metadata is null)
        {
            return NoSpecimen.Instance;
        }

        var innerValue = context.Resolve(metadata.Value.ValueType);
        return metadata.Value.FromMethod.Invoke(null, [innerValue])!;
    }

    private static (MethodInfo FromMethod, Type ValueType)? ResolveVogenMetadata(Type type)
    {
        if (!type.IsValueType)
        {
            return null;
        }

        var hasVogenAttribute = type.GetCustomAttributes(false)
            .Any(attr =>
                attr.GetType()
                    .FullName?.StartsWith("Vogen.ValueObjectAttribute", StringComparison.Ordinal)
                == true
            );

        if (!hasVogenAttribute)
        {
            return null;
        }

        var fromMethod = type.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(m =>
                m.Name == "From" && m.ReturnType == type && m.GetParameters().Length == 1
            );

        if (fromMethod is null)
        {
            return null;
        }

        var valueType = fromMethod.GetParameters()[0].ParameterType;
        return (fromMethod, valueType);
    }
}
