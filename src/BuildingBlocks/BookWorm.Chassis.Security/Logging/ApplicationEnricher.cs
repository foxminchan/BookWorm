using BookWorm.Chassis.Logging;
using BookWorm.Chassis.Security.Extensions;
using BookWorm.Constants.Other;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Compliance.Redaction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Enrichment;
using Microsoft.Extensions.Hosting;

namespace BookWorm.Chassis.Security.Logging;

internal sealed class ApplicationEnricher(
    IHttpContextAccessor httpContextAccessor,
    IRedactorProvider? redactorProvider = null
) : ILogEnricher
{
    public void Enrich(IEnrichmentTagCollector collector)
    {
        collector.Add(LoggingConstant.MachineName, Environment.MachineName);

        var httpContext = httpContextAccessor.HttpContext;

        if (httpContext is null)
        {
            return;
        }

        var userId = httpContext.User.GetUserId() ?? string.Empty;

        if (!string.IsNullOrEmpty(userId) && redactorProvider is not null)
        {
            userId = redactorProvider.GetRedactor(DataTaxonomy.PIIData).Redact(userId);
        }

        collector.Add(LoggingConstant.UserId, userId);
    }
}

public static class ApplicationEnricherExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        ///     Registers the <see cref="ApplicationEnricher" /> to enrich log events with application-specific properties such
        ///     as the machine name and user id.
        /// </summary>
        public void AddApplicationEnricher()
        {
            builder.Services.AddLogEnricher<ApplicationEnricher>();
        }
    }
}
