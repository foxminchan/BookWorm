using System.Text.RegularExpressions;
using ArchUnitNET.TUnit;
using BookWorm.ArchTests.Abstractions;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace BookWorm.ArchTests.Domain;

public sealed class CrossDomainDependencyTests : ArchUnitBaseTest
{
    private static readonly string[] _domains =
    [
        nameof(Catalog),
        nameof(Ordering),
        "Ordering.WebHooks",
        nameof(Rating),
        nameof(Basket),
        nameof(Notification),
    ];

    public static IEnumerable<(string SourceDomain, string TargetDomain)> DomainPairs()
    {
        return from source in _domains
            from target in _domains
            where source != target
            select (source, target);
    }

    [Test]
    [MethodDataSource(nameof(DomainPairs))]
    public void GivenDomains_WhenCheckingDependencies_ThenShouldNotDependOnOtherDomains(
        string sourceDomain,
        string targetDomain
    )
    {
        var escapedSource = Regex.Escape(sourceDomain);
        var escapedTarget = Regex.Escape(targetDomain);
        Types()
            .That()
            .ResideInNamespaceMatching($@"{nameof(BookWorm)}\.{escapedSource}\.Domain")
            .Should()
            .NotDependOnAny(
                Types()
                    .That()
                    .ResideInNamespaceMatching($"{nameof(BookWorm)}\\.{escapedTarget}\\.Domain")
            )
            .Because(
                $"""
                Domain {sourceDomain} must not depend on domain {targetDomain};
                bounded contexts stay independent.
                """
            )
            .Check(Architecture);
    }
}
