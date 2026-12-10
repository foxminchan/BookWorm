namespace BookWorm.AppHost.Extensions.Infrastructure;

internal static partial class AzureExtensions
{
    extension(IDistributedApplicationBuilder builder)
    {
        /// <summary>
        ///     Adds an Azure Application Insights resource when publishing to Azure.
        /// </summary>
        /// <param name="name">The resource name.</param>
        /// <returns>
        ///     The <see cref="AzureApplicationInsightsResource" /> builder when in publish mode;
        ///     otherwise, <see langword="null" />.
        /// </returns>
        public IResourceBuilder<AzureApplicationInsightsResource>? AddApplicationInsights(
            [ResourceName] string name
        )
        {
            return builder.ExecutionContext.IsPublishMode
                ? builder.AddAzureApplicationInsights(name).InGroup(ResourceGroups.Tooling)
                : null;
        }
    }

    extension<TResource>(IResourceBuilder<TResource> builder)
        where TResource : IResourceWithEnvironment
    {
        /// <summary>
        ///     References the Azure Application Insights resource when available, injecting
        ///     <c>APPLICATIONINSIGHTS_CONNECTION_STRING</c> into the consuming resource.
        /// </summary>
        /// <param name="appInsights">
        ///     The Application Insights resource builder, or <see langword="null" /> in run mode.
        /// </param>
        /// <returns>The resource builder for method chaining.</returns>
        public IResourceBuilder<TResource> WithApplicationInsights(
            IResourceBuilder<AzureApplicationInsightsResource>? appInsights
        )
        {
            return appInsights is not null ? builder.WithReference(appInsights) : builder;
        }
    }
}
