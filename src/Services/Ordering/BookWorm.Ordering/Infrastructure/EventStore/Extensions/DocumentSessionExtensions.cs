using System.Runtime.CompilerServices;
using BookWorm.Chassis.OpenTelemetry.ActivityScope;
using BookWorm.Ordering.Infrastructure.EventStore.Diagnostic;

namespace BookWorm.Ordering.Infrastructure.EventStore.Extensions;

internal static class DocumentSessionWithTelemetryExtensions
{
    extension(IDocumentSession documentSession)
    {
        public async Task Add<T>(
            Guid id,
            DomainEvent @event,
            IActivityScope activityScope,
            CancellationToken ct = default
        )
            where T : class
        {
            await documentSession.WithTelemetry<T>(
                activityScope,
                async token =>
                {
                    documentSession.Events.StartStream<T>(id, @event);
                    await documentSession.SaveChangesAsync(token);
                },
                ct
            );
        }

        public async Task GetAndUpdate<T>(
            Guid id,
            DomainEvent @event,
            IActivityScope activityScope,
            long? expectedVersion = null,
            CancellationToken cancellationToken = default
        )
            where T : class
        {
            await documentSession.WithTelemetry<T>(
                activityScope,
                async token =>
                {
                    if (expectedVersion.HasValue)
                    {
                        await documentSession.Events.WriteToAggregate<T>(
                            id,
                            checked((int)expectedVersion.Value),
                            stream => stream.AppendOne(@event),
                            token
                        );
                    }
                    else
                    {
                        await documentSession.Events.WriteToAggregate<T>(
                            id,
                            stream => stream.AppendOne(@event),
                            token
                        );
                    }
                },
                cancellationToken
            );
        }

        private async Task WithTelemetry<T>(
            IActivityScope activityScope,
            Func<CancellationToken, Task> run,
            CancellationToken cancellationToken,
            [CallerMemberName] string memberName = ""
        )
        {
            await activityScope.Run(
                $"{nameof(DocumentSessionWithTelemetryExtensions)}/{memberName}",
                (activity, token) =>
                {
                    documentSession.PropagateTelemetry(activity);

                    return run(token);
                },
                new()
                {
                    Kind = ActivityKind.Producer,
                    Tags = { { TelemetryTags.Stream, typeof(T).Name } },
                },
                cancellationToken
            );
        }
    }
}
