# Agent Instructions

BookWorm is a .NET 11 microservices application built around Aspire, DDD, and event-driven integration patterns. The codebase emphasizes Vertical Slice Architecture, CQRS, and clean service boundaries.

## Working style

- Prefer the repo task runner in [mise.toml](mise.toml) over raw `dotnet` or `bun` commands.
- Do not start the Aspire AppHost unless the user explicitly asks for runtime validation.
- For routine changes, use the smallest relevant build, test, lint, or type-check command.
- If AppHost code changes, restart only when validation is requested or the app is already running.
- After non-trivial code, contract, infrastructure, or workflow changes, check [docs](docs) for documentation drift and follow [.agents/rules/docs-sync.md](.agents/rules/docs-sync.md).

## Quick start

- Fresh clone: `mise install`, then `mise run prepare`
- Restore: `mise run restore`
- Build: `mise run build`
- Test: `mise run test`
- Format: `mise run format`
- Run the app: `mise run run` only when explicitly requested

## Project shape

- .NET 11 / C# 15 microservices with Aspire orchestration.
- AppHost: [src/Aspire/BookWorm.AppHost/AppHost.cs](src/Aspire/BookWorm.AppHost/AppHost.cs)
- Shared libraries: [src/BuildingBlocks](src/BuildingBlocks)
- Frontend: [src/Clients](src/Clients) (Bun + Turbo + Next.js 16 / React 19)
- Services: [src/Services](src/Services)
- Integrations: [src/Integrations](src/Integrations)
- Tests: [tests](tests)
- Documentation: [README.md](README.md), [docs](https://foxminchan.github.io/BookWorm/llms.txt)

## Common pitfalls

- `Mediator.SourceGenerator` is not `MediatR`.
- Test projects should end with `.UnitTests`, `.ContractTests`, or `.IntegrationTests`.
- Frontend lockfiles are Bun-managed, not npm or pnpm.
- Never modify [global.json](global.json) or [NuGet.config](NuGet.config) unless explicitly asked.

## Architecture and coding conventions

- Follow Vertical Slice Architecture and DDD boundaries.
- Use the source-generated CQRS model from `Mediator.SourceGenerator`; do not add `MediatR`.
- Keep endpoints, handlers, DbContexts, and tests `sealed` by default.
- Keep asynchronous flows fully `async`/`await` with `CancellationToken` propagation.
- Treat warnings as errors; use file-scoped namespaces and modern C# features where appropriate.
- Keep PostgreSQL identifiers and raw SQL in `snake_case`.
- Centralize package versions in [Directory.Packages.props](Directory.Packages.props); avoid pinning versions in individual project files.
- Frontend is Bun-based; use `bun run` from [src/Clients](src/Clients), not `npm` or `pnpm`.
- Keep secrets out of source control; use user secrets/local environment variables instead.

## Common patterns to preserve

- Event-driven services use WolverineFx + Kafka with outbox/inbox patterns.
- Auth is handled via Microsoft Entra ID; apply authorization at endpoint boundaries.
- Caching uses FusionCache; service boundaries should remain consistent with the existing architecture.
- API versioning is explicit; follow the existing `ApiVersions.V1` patterns.

## References

- [README.md](README.md)
- [.github/CONTRIBUTING.md](.github/CONTRIBUTING.md)
- [docs](https://foxminchan.github.io/BookWorm/llms.txt)
- [.agents/skills](.agents/skills)

## Official docs to prefer

- https://aspire.dev
- https://learn.microsoft.com/dotnet/aspire
- https://nuget.org
- https://www.eventcatalog.dev/llms.txt
