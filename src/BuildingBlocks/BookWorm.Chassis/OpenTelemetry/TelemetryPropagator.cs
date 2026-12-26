using System.Diagnostics;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;

namespace BookWorm.Chassis.OpenTelemetry;

public static class TelemetryPropagator
{
    private static readonly TextMapPropagator _propagator = Propagators.DefaultTextMapPropagator;

    /// <summary>
    ///     Extracts a <see cref="PropagationContext" /> from the specified carrier using the default text map propagator.
    /// </summary>
    /// <typeparam name="T">The carrier type.</typeparam>
    /// <param name="carrier">The carrier from which to read propagation headers.</param>
    /// <param name="getter">A delegate that retrieves header values by key from the carrier.</param>
    /// <returns>The extracted <see cref="PropagationContext" />.</returns>
    public static PropagationContext Extract<T>(
        T carrier,
        Func<T, string, IEnumerable<string>> getter
    )
    {
        return _propagator.Extract(default, carrier, getter);
    }

    extension(PropagationContext context)
    {
        /// <summary>
        ///     Injects the propagation context into the specified carrier using the default text map propagator.
        /// </summary>
        /// <typeparam name="T">The carrier type.</typeparam>
        /// <param name="carrier">The carrier into which propagation headers are written.</param>
        /// <param name="setter">A delegate that sets header key-value pairs on the carrier.</param>
        public void Inject<T>(T carrier, Action<T, string, string> setter)
        {
            _propagator.Inject(context, carrier, setter);
        }
    }

    extension(Activity? activity)
    {
        /// <summary>
        ///     Injects the activity's trace context and current baggage into the specified carrier.
        /// </summary>
        /// <typeparam name="T">The carrier type.</typeparam>
        /// <param name="carrier">The carrier into which propagation headers are written.</param>
        /// <param name="setter">A delegate that sets header key-value pairs on the carrier.</param>
        /// <returns>
        ///     The injected <see cref="PropagationContext" />, or <see langword="null" /> if <paramref name="activity" /> is
        ///     <see langword="null" />.
        /// </returns>
        public PropagationContext? Propagate<T>(T carrier, Action<T, string, string> setter)
        {
            if (activity?.Context is null)
            {
                return null;
            }

            var propagationContext = new PropagationContext(activity.Context, Baggage.Current);
            propagationContext.Inject(carrier, setter);

            return propagationContext;
        }
    }
}
