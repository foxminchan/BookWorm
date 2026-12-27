namespace BookWorm.Rating.Infrastructure.Moderation;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddReviewModeration()
        {
            builder.Services.AddSingleton<ModerationChannel>();
            builder.Services.AddScoped<IReviewModerator, DecisionReviewModerator>();
            builder.Services.AddHostedService<FeedbackModerationWorker>();
        }
    }
}
