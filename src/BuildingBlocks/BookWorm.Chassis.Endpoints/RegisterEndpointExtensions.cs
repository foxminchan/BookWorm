using Asp.Versioning.Builder;
using BookWorm.Constants.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Chassis.Endpoints;

public static class RegisterEndpointExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Scans the assembly that contains the specified type and registers all concrete
        ///     implementations of <see cref="IEndpoint" /> into the dependency injection container.
        /// </summary>
        /// <param name="type">
        ///     A marker type used to locate the target assembly for endpoint discovery.
        /// </param>
        public void AddEndpoints(Type type)
        {
            services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

            services.Scan(scan =>
                scan.FromAssembliesOf(type)
                    .AddClasses(
                        classes =>
                            classes
                                .AssignableTo<IEndpoint>()
                                .Where(typeInfo =>
                                    typeInfo is { IsAbstract: false, IsInterface: false }
                                ),
                        false
                    )
                    .AsImplementedInterfaces()
                    .WithTransientLifetime()
            );
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        ///     Maps all discovered <see cref="IEndpoint" /> implementations into a default v1 versioned API route group.
        /// </summary>
        /// <param name="resourceName">
        ///     An optional resource segment appended to the base route.
        ///     When <see langword="null" /> or empty, only the versioned base path is used.
        /// </param>
        public void MapEndpoints(string? resourceName = null)
        {
            var apiVersionSet = app.NewApiVersionSet()
                .HasApiVersion(ApiVersions.V1)
                .ReportApiVersions()
                .Build();

            app.MapEndpoints(apiVersionSet, resourceName);
        }

        /// <summary>
        ///     Maps all discovered <see cref="IEndpoint" /> implementations into a versioned API route group.
        /// </summary>
        /// <param name="apiVersionSet">
        ///     The API version set applied to the mapped endpoint group.
        /// </param>
        /// <param name="resourceName">
        ///     An optional resource segment appended to the base route.
        ///     When <see langword="null" /> or empty, only the versioned base path is used.
        /// </param>
        public void MapEndpoints(ApiVersionSet apiVersionSet, string? resourceName = null)
        {
            using var scope = app.Services.CreateScope();

            var endpoints = scope.ServiceProvider.GetRequiredService<IEnumerable<IEndpoint>>();

            var builder = app.MapGroup(
                    resourceName is null or { Length: 0 }
                        ? "/api/v{apiVersion:apiVersion}"
                        : $"/api/v{{apiVersion:apiVersion}}/{resourceName}"
                )
                .WithApiVersionSet(apiVersionSet);

            builder.DisableAntiforgery();

            foreach (var endpoint in endpoints)
            {
                endpoint.MapEndpoint(builder);
            }
        }
    }
}
