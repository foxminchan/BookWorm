using System.Diagnostics;

namespace BookWorm.Chassis.OpenTelemetry.ActivityScope;

internal sealed class ActivityScope : IActivityScope
{
    public Activity? Start(string name, StartActivityOptions options)
    {
        if (!ActivitySourceProvider.Instance.HasListeners())
        {
            return null;
        }

        return options.Parent.HasValue
            ? ActivitySourceProvider
                .Instance.CreateActivity(
                    $"{ActivitySourceProvider.DefaultSourceName}.{name}",
                    options.Kind,
                    options.Parent.Value,
                    idFormat: ActivityIdFormat.W3C,
                    tags: options.Tags
                )
                ?.Start()
            : ActivitySourceProvider
                .Instance.CreateActivity(
                    $"{ActivitySourceProvider.DefaultSourceName}.{name}",
                    options.Kind,
                    options.ParentId,
                    idFormat: ActivityIdFormat.W3C,
                    tags: options.Tags
                )
                ?.Start();
    }

    public async Task Run(
        string name,
        Func<Activity?, CancellationToken, Task> run,
        StartActivityOptions options,
        CancellationToken ct
    )
    {
        using var activity = Start(name, options);

        try
        {
            await run(activity, ct);
        }
        catch (Exception ex)
        {
            RecordException(activity, ex);
            throw;
        }
    }

    public async Task<TResult> Run<TResult>(
        string name,
        Func<Activity?, CancellationToken, Task<TResult>> run,
        StartActivityOptions options,
        CancellationToken ct
    )
    {
        using var activity = Start(name, options);

        try
        {
            return await run(activity, ct);
        }
        catch (Exception ex)
        {
            RecordException(activity, ex);
            throw;
        }
    }

    private static void RecordException(Activity? activity, Exception ex)
    {
        if (activity is null)
        {
            return;
        }

        activity.SetStatus(ActivityStatusCode.Error, ex.Message);
        activity.SetTag("error.type", ex.GetType().FullName);
        activity.AddException(ex);
    }
}
