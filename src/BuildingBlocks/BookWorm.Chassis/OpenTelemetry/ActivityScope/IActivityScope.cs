using System.Diagnostics;

namespace BookWorm.Chassis.OpenTelemetry.ActivityScope;

public interface IActivityScope
{
    /// <summary>
    ///     Starts a new <see cref="Activity" /> with default options.
    /// </summary>
    /// <param name="name">The operation name for the activity.</param>
    /// <returns>The started <see cref="Activity" />, or <see langword="null" /> if no listener sampled it.</returns>
    Activity? Start(string name)
    {
        return Start(name, new());
    }

    /// <summary>
    ///     Starts a new <see cref="Activity" /> using the specified options.
    /// </summary>
    /// <param name="name">The operation name for the activity.</param>
    /// <param name="options">Options configuring the activity kind, tags, links, and parent context.</param>
    /// <returns>The started <see cref="Activity" />, or <see langword="null" /> if no listener sampled it.</returns>
    Activity? Start(string name, StartActivityOptions options);

    /// <summary>
    ///     Executes an asynchronous delegate inside an <see cref="Activity" /> scope with default options.
    /// </summary>
    /// <param name="name">The operation name for the activity.</param>
    /// <param name="run">The delegate to execute within the activity scope.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task Run(string name, Func<Activity?, CancellationToken, Task> run, CancellationToken ct)
    {
        return Run(name, run, new(), ct);
    }

    /// <summary>
    ///     Executes an asynchronous delegate inside an <see cref="Activity" /> scope using the specified options.
    /// </summary>
    /// <param name="name">The operation name for the activity.</param>
    /// <param name="run">The delegate to execute within the activity scope.</param>
    /// <param name="options">Options configuring the activity kind, tags, links, and parent context.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task Run(
        string name,
        Func<Activity?, CancellationToken, Task> run,
        StartActivityOptions options,
        CancellationToken ct
    );

    /// <summary>
    ///     Executes an asynchronous delegate returning a result inside an <see cref="Activity" /> scope with default options.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="name">The operation name for the activity.</param>
    /// <param name="run">The delegate to execute within the activity scope.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task producing the delegate result.</returns>
    Task<TResult> Run<TResult>(
        string name,
        Func<Activity?, CancellationToken, Task<TResult>> run,
        CancellationToken ct
    )
    {
        return Run(name, run, new(), ct);
    }

    /// <summary>
    ///     Executes an asynchronous delegate returning a result inside an <see cref="Activity" /> scope using the specified
    ///     options.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="name">The operation name for the activity.</param>
    /// <param name="run">The delegate to execute within the activity scope.</param>
    /// <param name="options">Options configuring the activity kind, tags, links, and parent context.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task producing the delegate result.</returns>
    Task<TResult> Run<TResult>(
        string name,
        Func<Activity?, CancellationToken, Task<TResult>> run,
        StartActivityOptions options,
        CancellationToken ct
    );
}
