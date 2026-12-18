using BookWorm.Rating.Infrastructure.Summarizer.Models;
using BookWorm.Rating.Infrastructure.Summarizer.Workflows.Executors;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace BookWorm.Rating.UnitTests.Infrastructure.Summarizer;

public sealed class QualityAssessExecutorTests
{
    private readonly IWorkflowContext _context = Mock.Of<IWorkflowContext>();
    private readonly Mock<IDecisionClient> _decisionClient = new();
    private readonly QualityAssessExecutor _sut;

    public QualityAssessExecutorTests()
    {
        _sut = new(_decisionClient.Object);
    }

    [Test]
    public void GivenNullCandidate_WhenHandling_ThenShouldThrowArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(async () => await _sut.HandleAsync(null!, _context));
    }

    [Test]
    public async Task GivenAllCriteriaMet_WhenHandling_ThenReturnsHighConfidenceAndSatisfiedEvidence()
    {
        // Arrange
        SetupVerdict(
            groundsMetrics: 0.92,
            balancedCoverage: 0.88,
            clearLanguage: 0.95,
            dominantNegativePattern: 0.12,
            confidence: QualityAssessExecutor.QualityConfidence.High
        );

        var candidate = CreateCandidate();

        // Act
        var decision = await _sut.HandleAsync(candidate, _context);

        // Assert
        decision.Candidate.ShouldBe(candidate);
        decision.Assessment.DominantNegativePattern.ShouldBeFalse();
        decision.Assessment.Confidence.ShouldBe(
            nameof(QualityAssessExecutor.QualityConfidence.High)
        );
        decision.Assessment.Evidence.ShouldBe("All summary quality criteria satisfied.");
    }

    [Test]
    public async Task GivenMissingCriteria_WhenHandling_ThenDowngradesConfidenceToLowAndListsGaps()
    {
        // Arrange
        SetupVerdict(
            groundsMetrics: 0.30,
            balancedCoverage: 0.25,
            clearLanguage: 0.90,
            dominantNegativePattern: 0.82,
            confidence: QualityAssessExecutor.QualityConfidence.High
        );

        var candidate = CreateCandidate();

        // Act
        var decision = await _sut.HandleAsync(candidate, _context);

        // Assert
        decision.Assessment.DominantNegativePattern.ShouldBeTrue();
        decision.Assessment.Confidence.ShouldBe(
            nameof(QualityAssessExecutor.QualityConfidence.Low)
        );
        decision.Assessment.Evidence.ShouldContain("accurately reflect the average rating");
        decision.Assessment.Evidence.ShouldContain("capture both strengths and criticisms");
        decision.Assessment.Evidence.ShouldNotContain("clear, concise language");
    }

    private void SetupVerdict(
        double groundsMetrics,
        double balancedCoverage,
        double clearLanguage,
        double dominantNegativePattern,
        QualityAssessExecutor.QualityConfidence confidence
    )
    {
        var confidenceName = confidence.ToString();

        _decisionClient
            .Setup(c =>
                c.GetDecisionAsync(
                    It.IsAny<DecisionRequest>(),
                    It.IsAny<DecisionOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                (DecisionRequest request, DecisionOptions? _, CancellationToken _) =>
                    new DecisionResponse([
                        new BinaryDecisionAnswer(request.Questions[0].Id, groundsMetrics),
                        new BinaryDecisionAnswer(request.Questions[1].Id, balancedCoverage),
                        new BinaryDecisionAnswer(request.Questions[2].Id, clearLanguage),
                        new BinaryDecisionAnswer(request.Questions[3].Id, dominantNegativePattern),
                        new ChoiceDecisionAnswer(
                            request.Questions[4].Id,
                            confidenceName,
                            [new DecisionProbability(confidenceName, 0.95)]
                        ),
                    ])
            );
    }

    private static RatingSummaryCandidate CreateCandidate()
    {
        var summary = new RatingSummaryOutput(
            "Positive overall",
            "Pacing and prose",
            "Engaging plot",
            "Slow middle chapters",
            "Consistent 4.2/5 across 15 reviews",
            "None"
        );

        return new(summary, [], new(4.2, 15), 1);
    }
}
