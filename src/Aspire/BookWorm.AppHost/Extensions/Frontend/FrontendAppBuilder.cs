using Aspire.Hosting.ApplicationModel.Docker;
using BookWorm.AppHost.Extensions.Proxy;

namespace BookWorm.AppHost.Extensions.Frontend;

internal sealed class FrontendAppBuilder(
    FrontendWorkspaceBuilder workspace,
    string name,
    string turboFilter
)
{
    private const string AppUrlEnvironmentVariable = "NEXT_PUBLIC_APP_URL";
    private const string BuildStage = "build";

    private const string BunBaseImage = "oven/bun:1.4.5";

    private const string RuntimeUser = "bun";

    private string _healthCheckPath = "/";
    private bool _includeCopilot;
    private bool _includeEntraId = true;
    private string? _pathPrefix;

    public FrontendAppBuilder WithCopilot()
    {
        _includeCopilot = true;
        return this;
    }

    public FrontendAppBuilder WithHealthCheckPath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _healthCheckPath = path;
        return this;
    }

    public FrontendAppBuilder WithPathPrefix(string pathPrefix)
    {
        _pathPrefix = pathPrefix;
        return this;
    }

    public FrontendAppBuilder WithoutEntraId()
    {
        _includeEntraId = false;
        return this;
    }

    public IResourceBuilder<IResourceWithEndpoints> Build()
    {
        return workspace.Turbo is not null
            ? Configure(
                workspace
                    .Turbo.AddApp(name, turboFilter)
                    .WithHttpEndpoint(env: "PORT")
                    .WithMappedEndpointPort()
            )
            : Configure(AddContainer().WithHttpEndpoint(targetPort: 3000, env: "PORT"));
    }

    private IResourceBuilder<TResource> Configure<TResource>(IResourceBuilder<TResource> frontend)
        where TResource : IResourceWithEnvironment, IResourceWithEndpoints
    {
        var isRunMode = workspace.Builder.ExecutionContext.IsRunMode;
        var gatewayOrigin = ReferenceExpression.Create(
            $"{workspace.Gateway.GetBrowserEndpoint().PrimaryBrowserOrigin}"
        );

        frontend
            .WithOtlpExporter()
            .WithHttpHealthCheck(_healthCheckPath)
            .WithEnvironment(
                "NEXT_PUBLIC_GATEWAY_HTTPS",
                isRunMode ? workspace.Gateway.GetEndpoint(Uri.UriSchemeHttps) : gatewayOrigin
            )
            .WithEnvironment(
                "NEXT_PUBLIC_GATEWAY_HTTP",
                workspace.Gateway.GetEndpoint(Uri.UriSchemeHttp)
            )
            .WithEnvironment(
                AppUrlEnvironmentVariable,
                string.IsNullOrEmpty(_pathPrefix)
                    ? gatewayOrigin
                    : ReferenceExpression.Create($"{gatewayOrigin}{_pathPrefix}")
            );

        if (_includeCopilot)
        {
            frontend.WithEnvironment("NEXT_PUBLIC_COPILOT_ENABLED", "true");
        }

        if (_includeEntraId)
        {
            frontend.WithEntraId(workspace.EntraId, workspace.Gateway, _pathPrefix);
        }

        return frontend;
    }

    private IResourceBuilder<ContainerResource> AddContainer()
    {
        return workspace.Builder.AddDockerfileBuilder(
            name,
            workspace.WorkingDirectory,
            context =>
            {
                ConfigureDockerfile(
                    context.Builder,
                    name,
                    turboFilter,
                    _includeCopilot,
                    workspace.WorkingDirectory
                );
                return Task.CompletedTask;
            },
            "runtime"
        );
    }

    private static void ConfigureDockerfile(
        DockerfileBuilder builder,
        string appName,
        string appTurboFilter,
        bool includeCopilot,
        string workingDirectory
    )
    {
        var buildStage = builder
            .From(BunBaseImage, BuildStage)
            .WorkDir("/app")
            .Copy("package.json", ".")
            .Copy("bun.lock", ".");

        // Copy only workspace manifests first so all 3 frontend apps share a single cached bun install layer
        foreach (var manifestPath in GetWorkspaceManifestPaths(workingDirectory))
        {
            buildStage.Copy(manifestPath, manifestPath);
        }

        buildStage.Run("bun install --frozen-lockfile").Copy(".", ".");

        if (includeCopilot)
        {
            buildStage.Env("NEXT_PUBLIC_COPILOT_ENABLED", "true");
        }

        buildStage
            .Run($"bunx turbo build --filter={appTurboFilter}")
            .Run($"rm -f /app/apps/{appName}/public/mockServiceWorker.js");

        const string ownership = $"{RuntimeUser}:{RuntimeUser}";

        builder
            .From(BunBaseImage, "runtime")
            .WorkDir("/app")
            .Run($"chown {ownership} /app")
            .CopyFrom(BuildStage, $"/app/apps/{appName}/.next/standalone", ".", ownership)
            .CopyFrom(
                BuildStage,
                $"/app/apps/{appName}/.next/static",
                $"./apps/{appName}/.next/static",
                ownership
            )
            .CopyFrom(
                BuildStage,
                $"/app/apps/{appName}/public",
                $"./apps/{appName}/public",
                ownership
            )
            .Env("NODE_ENV", "production")
            .Env("NEXT_TELEMETRY_DISABLED", "1")
            .Env("HOSTNAME", "0.0.0.0")
            .User(RuntimeUser)
            .Expose(3000)
            .Entrypoint(["bun", $"apps/{appName}/server.js"]);
    }

    private static IEnumerable<string> GetWorkspaceManifestPaths(string workingDirectory)
    {
        string[] workspaceDirs = ["apps", "packages"];

        return workspaceDirs
            .Select(dir => Path.Combine(workingDirectory, dir))
            .Where(Directory.Exists)
            .SelectMany(Directory.EnumerateDirectories)
            .Select(dir => Path.Combine(dir, "package.json"))
            .Where(File.Exists)
            .Select(path => Path.GetRelativePath(workingDirectory, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal);
    }
}
