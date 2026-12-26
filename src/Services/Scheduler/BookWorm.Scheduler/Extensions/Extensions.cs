using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Scheduler.Jobs;

namespace BookWorm.Scheduler.Extensions;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddApplicationServices()
        {
            var services = builder.Services;

            builder.AddEventBus<ISchedulerApiMarker>(opts =>
                opts.UsePostgresOutbox(builder.Configuration, Components.Database.Scheduler)
            );

            services.AddQuartz(builder.Configuration.GetSection("Quartz"), q =>
            {
                q.UseJobHistoryLogging();
                q.UseStructuredTriggerLogging();
                q.AddJobTimeout(TimeSpan.FromMinutes(2));
                q.UseDefaultThreadPool(tp => tp.MaxConcurrency = Environment.ProcessorCount);
                q.AddJobListener<JobTelemetryListener>();

                q.UseJsonSchedulingConfiguration(x =>
                {
                    x.Files.Add("~/jobs.json");
                    x.FailOnFileNotFound = true;
                    x.FailOnSchedulingError = true;
                });

                if (
                    !string.IsNullOrWhiteSpace(
                        builder.Configuration["Quartz:DashboardAgent:Endpoint"]
                    )
                )
                {
                    q.UseDashboardAgent(agent =>
                        agent.IsJobTypeAllowed = name =>
                            name.StartsWith("BookWorm.Scheduler.Jobs.", StringComparison.Ordinal)
                    );
                }
            });

            services.AddQuartzExecutionHistory(options =>
            {
                options.Retention = TimeSpan.FromDays(30);
                options.MaxEntriesPerScheduler = 100_000;
            });

            services.ConfigureAll<QuartzHealthCheckOptions>(options =>
            {
                options.RequireSuccessWithin(
                    new(nameof(ProcessVectorBatchJob), nameof(Scheduler)),
                    TimeSpan.FromMinutes(15)
                );
                options.RequireSuccessWithin(
                    new(nameof(HeartbeatJob), nameof(Scheduler)),
                    TimeSpan.FromMinutes(2)
                );
                options.RequireSuccessWithin(
                    new(nameof(CheckAbandonedBasketsJob), nameof(Scheduler)),
                    TimeSpan.FromHours(2)
                );
            });

            builder.AddAzureNpgsqlDataSource(Components.Database.Scheduler);

            builder.AddQuartzPersistentStore(Components.Database.Scheduler, settings =>
                settings.Clustered = true
            );

            services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);
        }
    }
}
