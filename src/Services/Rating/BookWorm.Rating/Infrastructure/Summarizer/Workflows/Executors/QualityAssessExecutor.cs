namespace BookWorm.Rating.Infrastructure.Summarizer.Workflows.Executors;

internal sealed class QualityAssessExecutor(IDecisionClient decisionClient)
    : Executor<RatingSummaryCandidate, QualityAssessmentDecision>(nameof(QualityAssessExecutor))
{
    private const double CriterionThreshold = 0.5;

    private static readonly DecisionDefinition<QualityVerdict> _qualityDecision =
        DecisionDefinition<QualityVerdict>.Create(builder =>
        {
            builder.BinaryProbability(v => v.GroundsMetrics);
            builder.BinaryProbability(v => v.BalancedCoverage);
            builder.BinaryProbability(v => v.ClearLanguage);
            builder.BinaryProbability(v => v.DominantNegativePattern);
            builder.Choice(v => v.Confidence);
        });

    public override async ValueTask<QualityAssessmentDecision> HandleAsync(
        RatingSummaryCandidate message,
        IWorkflowContext context,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(message);

        var state = new QualityAssessmentState(
            message.Metrics.AverageRating,
            message.Metrics.ReviewCount,
            message.Summary.ToText()
        );

        var response = await decisionClient.GetDecisionAsync(
            state,
            _qualityDecision,
            cancellationToken: cancellationToken
        );

        var verdict = response.Result;
        List<string> missing = [];

        if (verdict.GroundsMetrics < CriterionThreshold)
        {
            missing.Add("accurately reflect the average rating and total review count");
        }

        if (verdict.BalancedCoverage < CriterionThreshold)
        {
            missing.Add("capture both strengths and criticisms from the reviews");
        }

        if (verdict.ClearLanguage < CriterionThreshold)
        {
            missing.Add("use clear, concise language suitable for bookstore shoppers");
        }

        var evidence =
            missing.Count == 0
                ? "All summary quality criteria satisfied."
                : $"The summary does not yet: {string.Join("; ", missing)}.";

        var confidence =
            missing.Count > 0 ? nameof(RatingConfidenceLevel.Low) : verdict.Confidence.ToString();

        var assessment = new QualityAssessmentOutput
        {
            DominantNegativePattern = verdict.DominantNegativePattern >= CriterionThreshold,
            Evidence = evidence,
            Confidence = confidence,
        };

        return new(message, assessment);
    }

    internal enum QualityConfidence : byte
    {
        [Description("The summary misses key metrics, balance, or clarity.")]
        Low = 0,

        [Description("The summary covers the main points with minor gaps.")]
        Medium = 1,

        [Description("The summary is accurate, balanced, and clear.")]
        High = 2,
    }

    private sealed record QualityAssessmentState(
        double AverageRating,
        int ReviewCount,
        string Summary
    );

    private sealed record QualityVerdict(
        [Description(
            "Does the summary accurately reflect the average rating and total review count?"
        )]
            double GroundsMetrics,
        [Description("Does the summary capture both strengths and criticisms from the reviews?")]
            double BalancedCoverage,
        [Description(
            "Is the summary written in clear, concise language suitable for bookstore shoppers?"
        )]
            double ClearLanguage,
        [Description("Do the reviews show a dominant negative pattern?")]
            double DominantNegativePattern,
        [Description("How confident is this quality assessment of the summary?")]
            QualityConfidence Confidence
    );
}
