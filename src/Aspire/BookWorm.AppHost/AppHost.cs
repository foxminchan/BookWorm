using BookWorm.AppHost.Extensions.Proxy;

var builder = DistributedApplication.CreateBuilder(args);

var containerAppEnvironment = builder
    .AddAzureContainerAppEnvironment(Components.Azure.ContainerApp)
    .ProvisionAsService(builder.Environment);

var appInsights = builder.AddApplicationInsights(Components.Azure.ApplicationInsights);

// Add Azure Managed Redis, Qdrant, and Kafka
var redis = builder
    .AddAzureManagedRedis(Components.Redis)
    .RunAsLocalContainer()
    .ProvisionAsService(builder.Environment)
    .InGroup(ResourceGroups.Data);

var qdrant = builder.ExecutionContext.IsRunMode
    ? builder
        .AddQdrant(Components.VectorDb)
        .WithDataVolume()
        .WithLifetime(ContainerLifetime.Persistent)
    : builder.AddConnectionString(Components.VectorDb);

qdrant.InGroup(ResourceGroups.Data);

var (broker, schemaRegistry) = builder.AddMessaging(Components.Broker, Components.SchemaRegistry);

// Add Azure Blob Storage
var storage = builder
    .AddAzureStorage(Components.Azure.Storage.Resource)
    .RunAsLocalContainer()
    .InGroup(ResourceGroups.Data);

var catalogContainer = storage
    .AddBlobContainer(Components.Azure.Storage.BlobContainer(Services.Catalog))
    .WithAzureStorageExplorer();

var chatSessionContainer = storage
    .AddBlobContainer(Components.Azure.Storage.BlobContainer(Services.Chat))
    .WithAzureStorageExplorer();

// Add Azure Postgres Flexible Server and Databases
var postgres = builder
    .AddAzurePostgresFlexibleServer(Components.Postgres)
    .RunAsLocalContainer()
    .ProvisionAsService(builder.Environment)
    .InGroup(ResourceGroups.Data);

var catalogDb = postgres.AddDatabase(Components.Database.Catalog).WithPostgresMcp();
var orderingDb = postgres.AddDatabase(Components.Database.Ordering).WithPostgresMcp();
var webhooksDb = postgres.AddDatabase(Components.Database.WebHooks).WithPostgresMcp();
var schedulerDb = postgres.AddDatabase(Components.Database.Scheduler).WithPostgresMcp();

// Add Azure Cosmos DB
var cosmos = builder
    .AddAzureCosmosDB(Components.Cosmos)
    .RunAsLocalContainer()
    .ProvisionAsService(builder.Environment)
    .InGroup(ResourceGroups.Data);

var ratingDb = cosmos.AddCosmosDatabase(Components.Database.Rating);
var feedbacks = ratingDb.AddContainer(Components.Container.Feedbacks, "/bookId");
var verifiedPurchases = ratingDb.AddContainer(Components.Container.VerifiedPurchases, "/bookId");

// Add AI and Foundry components
var foundry = builder.AddFoundry(Components.Foundry.Resource).InGroup(ResourceGroups.AI);
var project = foundry.AddProject(Components.Foundry.Project);

project.AddModelDeployment(Components.Foundry.ChatCompletion, FoundryModel.Microsoft.ModelRouter);
project.AddModelDeployment(Components.Foundry.Decision, FoundryModel.Microsoft.MicrosoftDecision1);
project.AddModelDeployment(Components.Foundry.Embedding, FoundryModel.Cohere.EmbedV40);

var presidioAnalyzer = builder
    .AddPresidioAnalyzer(Components.Presidio.Analyzer)
    .WithLifetime(ContainerLifetime.Persistent)
    .InGroup(ResourceGroups.AI);

var presidioAnonymizer = builder
    .AddPresidioAnonymizer(Components.Presidio.Anonymizer)
    .WithLifetime(ContainerLifetime.Persistent)
    .InGroup(ResourceGroups.AI);

// Add Azure Entra ID and Agent Identities
var entraId = builder.AddEntraId(Components.Azure.EntraId).InGroup(ResourceGroups.Security);
var entraAgentIdentities = builder.AddEntraAgentIdentities(entraId);

// Add services and their dependencies
var catalogApi = builder
    .AddDotnetProject(
        Services.Catalog,
        RepositoryPaths.ServiceProjectPath(nameof(Services.Catalog))
    )
    .WithReference(broker)
    .WaitFor(broker)
    .WithReference(schemaRegistry)
    .WaitFor(schemaRegistry)
    .WithReference(catalogDb)
    .WaitFor(catalogDb)
    .WithReference(redis)
    .WaitFor(redis)
    .WithReference(qdrant)
    .WaitFor(qdrant)
    .WithEntraId(entraId)
    .WithApplicationInsights(appInsights)
    .WithReference(catalogContainer)
    .WaitFor(catalogContainer)
    .WithReference(project)
    .WithRoleAssignments(storage, StorageBuiltInRole.StorageBlobDataContributor)
    .WithRoleAssignments(foundry, CognitiveServicesBuiltInRole.CognitiveServicesUser)
    .WithDisplayUrls()
    .InGroup(ResourceGroups.Services, ResourceDisplayOrder.Services);

var mcp = builder
    .AddDotnetProject(
        Services.McpTools,
        RepositoryPaths.ServiceProjectPath(nameof(Services.McpTools))
    )
    .WithReference(catalogApi)
    .WithEntraId(entraId)
    .WithApplicationInsights(appInsights)
    .WithDisplayUrls()
    .InGroup(ResourceGroups.Services, ResourceDisplayOrder.Services);

const string hmacKeyEnvVar = "HMAC__Key";

var hmacKey = builder.AddSecret(Components.Secret.HmacKey);

var basketApi = builder
    .AddDotnetProject(Services.Basket, RepositoryPaths.ServiceProjectPath(nameof(Services.Basket)))
    .WithReference(redis)
    .WaitFor(redis)
    .WithReference(broker)
    .WaitFor(broker)
    .WithReference(schemaRegistry)
    .WaitFor(schemaRegistry)
    .WithReference(catalogApi)
    .WithEntraId(entraId)
    .WithApplicationInsights(appInsights)
    .WithEnvironment(hmacKeyEnvVar, hmacKey)
    .WithDisplayUrls()
    .InGroup(ResourceGroups.Services, ResourceDisplayOrder.Services);

var orderingApi = builder
    .AddDotnetProject(
        Services.Ordering,
        RepositoryPaths.ServiceProjectPath(nameof(Services.Ordering))
    )
    .WithReference(orderingDb)
    .WaitFor(orderingDb)
    .WithReference(broker)
    .WaitFor(broker)
    .WithReference(schemaRegistry)
    .WaitFor(schemaRegistry)
    .WithReference(redis)
    .WaitFor(redis)
    .WithEntraId(entraId)
    .WithApplicationInsights(appInsights)
    .WithReference(catalogApi)
    .WaitFor(catalogApi)
    .WithReference(basketApi)
    .WithEnvironment(hmacKeyEnvVar, hmacKey)
    .WithDisplayUrls()
    .InGroup(ResourceGroups.Services, ResourceDisplayOrder.Services);

var orderingWebHooksApi = builder
    .AddDotnetProject(
        Services.OrderingWebHooks,
        RepositoryPaths.ServiceProjectPath(nameof(Services.Ordering), "BookWorm.Ordering.WebHooks")
    )
    .WithReference(webhooksDb)
    .WaitFor(webhooksDb)
    .WithReference(broker)
    .WaitFor(broker)
    .WithReference(schemaRegistry)
    .WaitFor(schemaRegistry)
    .WithEntraId(entraId)
    .WithApplicationInsights(appInsights)
    .WithEnvironment(hmacKeyEnvVar, hmacKey)
    .WithWebhookSigningKey()
    .WithDisplayUrls()
    .InGroup(ResourceGroups.Services, ResourceDisplayOrder.Services);

var chatApi = builder
    .AddDotnetProject(Services.Chat, RepositoryPaths.ServiceProjectPath(nameof(Services.Chat)))
    .WithReference(project)
    .WithReference(mcp)
    .WaitFor(mcp)
    .WithEntraId(entraId)
    .WithApplicationInsights(appInsights)
    .WithEntraAgentIdentity(
        entraAgentIdentities?.Chat,
        (Services.Rating, entraAgentIdentities?.Rating)
    )
    .WithReference(presidioAnalyzer)
    .WaitFor(presidioAnalyzer)
    .WithReference(presidioAnonymizer)
    .WaitFor(presidioAnonymizer)
    .WithReference(chatSessionContainer)
    .WaitFor(chatSessionContainer)
    .WithRoleAssignments(storage, StorageBuiltInRole.StorageBlobDataContributor)
    .WithRoleAssignments(foundry, CognitiveServicesBuiltInRole.CognitiveServicesUser)
    .WithDisplayUrls()
    .InGroup(ResourceGroups.Services, ResourceDisplayOrder.Services);

var ratingApi = builder
    .AddDotnetProject(Services.Rating, RepositoryPaths.ServiceProjectPath(nameof(Services.Rating)))
    .WithReference(project)
    .WithReference(feedbacks)
    .WaitFor(feedbacks)
    .WithReference(verifiedPurchases)
    .WaitFor(verifiedPurchases)
    .WithReference(redis)
    .WaitFor(redis)
    .WithReference(mcp)
    .WithReference(broker)
    .WaitFor(broker)
    .WithReference(schemaRegistry)
    .WaitFor(schemaRegistry)
    .WithEntraId(entraId)
    .WithApplicationInsights(appInsights)
    .WithEntraAgentIdentity(entraAgentIdentities?.Rating)
    .WithReference(presidioAnalyzer)
    .WaitFor(presidioAnalyzer)
    .WithReference(presidioAnonymizer)
    .WaitFor(presidioAnonymizer)
    .WithRoleAssignments(foundry, CognitiveServicesBuiltInRole.CognitiveServicesUser)
    .WithDisplayUrls()
    .InGroup(ResourceGroups.Services, ResourceDisplayOrder.Services);

chatApi.WithReference(ratingApi).WaitFor(ratingApi);

builder
    .AddDotnetProject(
        Services.Notification,
        RepositoryPaths.ServiceProjectPath(nameof(Services.Notification))
    )
    .WithEmailProvider()
    .WithReference(broker)
    .WaitFor(broker)
    .WithReference(schemaRegistry)
    .WaitFor(schemaRegistry)
    .WithReference(redis)
    .WaitFor(redis)
    .WithApplicationInsights(appInsights)
    .WithEnvironment(hmacKeyEnvVar, hmacKey)
    .WithDisplayUrls(path: Http.Endpoints.AlivenessEndpointPath)
    .InGroup(ResourceGroups.Services, ResourceDisplayOrder.Services);

var quartzDashboard = builder
    .AddQuartzDashboard(Components.QuartzDashboard)
    .WithEntraId(entraId)
    .WithApplicationInsights(appInsights)
    .WithEnvironment("Quartz__Dashboard__ApplicationName", nameof(BookWorm))
    .InGroup(ResourceGroups.Tooling, ResourceDisplayOrder.Tooling);

if (builder.ExecutionContext.IsRunMode)
{
    quartzDashboard.WithExternalHttpEndpoints();
}

builder
    .AddDotnetProject(
        Services.Scheduler,
        RepositoryPaths.ServiceProjectPath(nameof(Services.Scheduler))
    )
    .WithReference(broker)
    .WaitFor(broker)
    .WithReference(schemaRegistry)
    .WaitFor(schemaRegistry)
    .WithReference(schedulerDb)
    .WaitFor(schedulerDb)
    .WithReference(quartzDashboard)
    .WithApplicationInsights(appInsights)
    .WithDisplayUrls(path: Http.Endpoints.AlivenessEndpointPath)
    .WithExplicitStart()
    .InGroup(ResourceGroups.Services, ResourceDisplayOrder.Services);

// Add Functions projects for Finance and Catalog Ingestion
builder
    .AddAzureFunctionsProject(
        Services.Finance,
        RepositoryPaths.ServiceProjectPath(nameof(Services.Finance))
    )
    .WithHostStorage(storage)
    .WithDurableTaskHub(
        Components.Azure.DurableTask.Scheduler,
        Components.Azure.DurableTask.TaskHub
    )
    .WithReference(broker)
    .WaitFor(broker)
    .WithReference(schemaRegistry)
    .WaitFor(schemaRegistry)
    .WithEnvironment("BrokerList", broker.Resource.ConnectionStringExpression)
    .WithApplicationInsights(appInsights)
    .WithRoleAssignments(storage, StorageBuiltInRole.StorageBlobDataOwner)
    .InGroup(ResourceGroups.Functions, ResourceDisplayOrder.Functions);

builder
    .AddAzureFunctionsProject(
        Services.CatalogIngestion,
        RepositoryPaths.ServiceProjectPath(nameof(Services.Catalog), "BookWorm.Catalog.Ingestion")
    )
    .WithHostStorage(storage)
    .WithReference(broker)
    .WaitFor(broker)
    .WithReference(schemaRegistry)
    .WaitFor(schemaRegistry)
    .WithEnvironment("BrokerList", broker.Resource.ConnectionStringExpression)
    .WithReference(catalogDb)
    .WaitFor(catalogDb)
    .WithReference(qdrant)
    .WaitFor(qdrant)
    .WithReference(project)
    .WithApplicationInsights(appInsights)
    .WithRoleAssignments(foundry, CognitiveServicesBuiltInRole.CognitiveServicesUser)
    .WithRoleAssignments(storage, StorageBuiltInRole.StorageBlobDataOwner)
    .InGroup(ResourceGroups.Functions, ResourceDisplayOrder.Functions);

// Add API Gateway and Frontend Apps
var gatewayBuilder = builder
    .AddApiGatewayProxy()
    .WithService(chatApi)
    .WithService(ratingApi)
    .WithService(orderingApi)
    .WithService(orderingWebHooksApi)
    .WithService(basketApi)
    .WithService(catalogApi)
    .WithEntraProxy(entraId);

gatewayBuilder
    .Resource.WithComputeEnvironment(containerAppEnvironment)
    .WithApplicationInsights(appInsights);

var (storefront, commerce, backoffice) = builder.AddFrontendApps(gatewayBuilder.Resource, entraId);

gatewayBuilder
    .WithFrontend(backoffice, "/backoffice", zoneName: Clients.BackOffice)
    .WithMicrofrontends(storefront, commerce)
    .Build()
    .InGroup(ResourceGroups.Edge, ResourceDisplayOrder.Edge);

storefront.InGroup(ResourceGroups.Edge, ResourceDisplayOrder.Edge);
commerce.InGroup(ResourceGroups.Edge, ResourceDisplayOrder.Edge);
backoffice.InGroup(ResourceGroups.Edge, ResourceDisplayOrder.Edge);

// MCP tools are not routed through the gateway but still need a CORS policy outside Development
mcp.WithMcpCors(gatewayBuilder.Resource);

// Add Scalar and MCP Inspector in run mode, or provision storage in publish mode
if (builder.ExecutionContext.IsRunMode)
{
    builder
        .AddScalar(entraId)
        .InGroup(ResourceGroups.Tooling, ResourceDisplayOrder.Tooling)
        .WithOpenAPI(chatApi, basketApi, ratingApi, catalogApi, orderingApi, orderingWebHooksApi);

    builder
        .AddMcpInspector(Components.Inspector)
        .WithMcpServer(mcp)
        .InGroup(ResourceGroups.Tooling, ResourceDisplayOrder.Tooling);
}
else
{
    storage.ProvisionAsService(builder.Environment);
    containerAppEnvironment.AssignComputeResources();
    builder.AddConfigValidation().AddSmokeTests(gatewayBuilder.Resource);
}

await builder.Build().RunAsync();
