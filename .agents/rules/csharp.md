---
trigger: glob
globs: "**/*.cs"
description: Guidelines for building C# applications in BookWorm
---

# C# Development

## Language and Runtime

- Target **.NET 11** (`net11.0`) and **C# 15** (`LangVersion=preview`, `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`, `runtime-async=on`).
- Prefer modern C# constructs: file-scoped namespaces, primary constructors, collection expressions (`[...]`), pattern matching, switch expressions, and `nameof`.
- Keep endpoints, command/query records, handlers, validators, DbContexts, and test classes `sealed` by default.
- Write self-documenting code; avoid redundant per-function comments and reserve comments for non-obvious design decisions ("why", not "what").

## Naming and Formatting

- Follow the rules in [.editorconfig](../../.editorconfig) and format C# code with **CSharpier** (`mise run format:cs` or `dnx csharpier format .`).
- Use `PascalCase` for types, methods, properties, public members, and `const` fields.
- Use `camelCase` for local variables and parameters, and `_camelCase` for `private static readonly` fields.
- Prefix interface names with `I` (e.g., `IAuthorRepository`, `IEndpoint`).
- Keep PostgreSQL identifiers and raw SQL in `snake_case`.

## Architecture, CQRS, and Endpoints

- Follow **Vertical Slice Architecture** (`Features/<Feature>/<Slice>`) and **Domain-Driven Design** (`Domain/AggregatesModel`).
- Use the source-generated CQRS model from **`Mediator.SourceGenerator`** (`ICommand<T>`, `ICommandHandler<TCommand, TResponse>`, `IQuery<T>`, `IQueryHandler<TQuery, TResponse>` returning `ValueTask<T>`). Never add or use `MediatR`.
- Implement HTTP endpoints using **Minimal APIs** via `IEndpoint` (do not use MVC controllers).
- Apply explicit API versioning (`ApiVersions.V1`) with `Asp.Versioning.OpenApi` and document endpoints for **Scalar** (`WithTags`, `WithName`, `WithSummary`, `WithDescription`, `Produces*`).
- Use **Vogen** value objects for strongly-typed domain IDs (e.g., `BookId`, `AuthorId`) and `Guid.CreateVersion7()` when generating new GUIDs.

## Nullable and Async Conventions

- Declare variables non-nullable by default, validate inputs at boundaries, and trust C# null annotations internally.
- Always use `is null` or `is not null` instead of `== null` or `!= null`.
- Keep asynchronous flows fully `async`/`await` and propagate `CancellationToken` through every async call.

## Data Access, Caching, and Messaging

- Use **Entity Framework Core** with **PostgreSQL** (`Aspire.Azure.Npgsql.EntityFrameworkCore.PostgreSQL` + `EFCore.NamingConventions`), **Azure Cosmos DB**, **Redis**, or **Qdrant** according to each service's data store.
- Implement repository and `IUnitOfWork` patterns for domain aggregates.
- Use **FusionCache** (`ZiggyCreatures.FusionCache`) with Redis backplane and distributed locking for caching.
- Use **WolverineFx + Kafka** with transactional outbox/inbox patterns for event-driven integration across services.

## Authentication, Validation, and Observability

- Handle authentication and authorization via **Microsoft Entra ID** (`Microsoft.Identity.Web`). Apply `.RequireAuthorization(...)` and `.RequirePerUserRateLimit()` at endpoint boundaries.
- Implement request validation using **FluentValidation** (`AbstractValidator<T>`) in the vertical slice pipeline; do not use Data Annotations on commands/queries.
- Return standardized RFC 9457 `ProblemDetails` and `TypedResults` from Minimal API endpoints.
- Use **OpenTelemetry** and standard `ILogger` configured through Aspire `ServiceDefaults` for structured logging, metrics, and distributed tracing (do not introduce Serilog or Application Insights SDKs).

## Testing

- Name test projects ending with `.UnitTests`, `.ContractTests`, or `.IntegrationTests`.
- Use **TUnit** (`[Test]`, `[Arguments]`), **Shouldly** (`ShouldBe`, `ShouldThrow`), **Moq**, **Bogus**, **ArchUnitNET** (`TngTech.ArchUnitNET.TUnit`), and **PactNet**.
- Follow the `Given..._When..._ThenShould...` naming convention for test methods.
- Structure test bodies with explicit `// Arrange`, `// Act`, and `// Assert` comments.

## Dependencies and Orchestration

- Centralize all package versions in [Directory.Packages.props](../../Directory.Packages.props) and [Versions.props](../../Versions.props); never pin package versions in individual `.csproj` files.
- Orchestrate services and infrastructure resources through **.NET Aspire** ([AppHost.cs](../../src/Aspire/BookWorm.AppHost/AppHost.cs)) and run build/test/format workflows via [mise.toml](../../mise.toml).
