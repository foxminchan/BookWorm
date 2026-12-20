using Aspire.Hosting.Pipelines;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.AppHost.Extensions.Pipeline;

internal static partial class PipelineExtensions
{
    private const string ValidateConfigStepName = "validate-config";

    private static readonly (string Label, string[] ConfigKeys)[] _requiredConfigEntries =
    [
        ("Azure:ResourceGroup", ["Azure:ResourceGroup"]),
        (
            "Parameters:email-smtp-endpoint",
            ["Parameters:email-smtp-endpoint", "Parameters:email_smtp_endpoint"]
        ),
        (
            "Parameters:email-smtp-username",
            ["Parameters:email-smtp-username", "Parameters:email_smtp_username"]
        ),
        (
            "Parameters:email-smtp-password",
            ["Parameters:email-smtp-password", "Parameters:email_smtp_password"]
        ),
        (
            "Parameters:email-sender-address",
            ["Parameters:email-sender-address", "Parameters:email_sender_address"]
        ),
        ($"ConnectionStrings:{Components.Broker}", [$"ConnectionStrings:{Components.Broker}"]),
        ($"ConnectionStrings:{Components.VectorDb}", [$"ConnectionStrings:{Components.VectorDb}"]),
    ];

    extension(IDistributedApplicationBuilder builder)
    {
        public IDistributedApplicationBuilder AddConfigValidation()
        {
            if (builder.ExecutionContext.IsRunMode)
            {
                return builder;
            }

            builder.Pipeline.AddStep(
                ValidateConfigStepName,
                ValidateConfigurationAsync,
                requiredBy: WellKnownPipelineSteps.Build
            );

            return builder;
        }
    }

    private static async Task ValidateConfigurationAsync(PipelineStepContext context)
    {
        var task = await context.ReportingStep.CreateTaskAsync(
            "Validate required deployment configuration",
            context.CancellationToken
        );

        var configuration = context.Services.GetRequiredService<IConfiguration>();
        var missing = _requiredConfigEntries
            .Where(entry =>
                entry.ConfigKeys.All(key => string.IsNullOrWhiteSpace(configuration[key]))
            )
            .Select(entry => entry.Label)
            .ToArray();

        if (missing.Length > 0)
        {
            var message =
                $"Missing required deployment configuration: {string.Join(", ", missing)}";
            await task.FailAsync(message, context.CancellationToken);
            throw new InvalidOperationException(message);
        }

        await task.SucceedAsync(
            $"Validated {_requiredConfigEntries.Length} required deployment configuration entries",
            context.CancellationToken
        );
    }
}
