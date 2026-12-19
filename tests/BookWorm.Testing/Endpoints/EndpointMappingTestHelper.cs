using System.Reflection;
using BookWorm.Chassis.Endpoints;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;

namespace BookWorm.Testing.Endpoints;

public static class EndpointMappingTestHelper
{
    public static void AssertAllEndpointsMap(Assembly assembly)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddApiVersioning();
        builder.Services.AddSingleton(Mock.Of<ISender>());
        var app = builder.Build();
        var group = app.NewVersionedApi().MapGroup("/api/v{version:apiVersion}");
        var endpointTypes = assembly
            .GetTypes()
            .Where(t =>
                t is { IsAbstract: false, IsInterface: false }
                && typeof(IEndpoint).IsAssignableFrom(t)
            )
            .ToList();

        foreach (
            var endpoint in endpointTypes.Select(type => (IEndpoint)Activator.CreateInstance(type)!)
        )
        {
            endpoint.MapEndpoint(group);
        }

        var endpoints = ((IEndpointRouteBuilder)app)
            .DataSources.SelectMany(ds => ds.Endpoints)
            .ToList();
        endpoints.Count.ShouldBe(endpointTypes.Count);
    }
}
