---
trigger: always_on
description: Audit and update docs/ after code changes to prevent documentation drift
---

# Documentation Drift Prevention

After changing code, configuration, infrastructure, contracts, or workflows outside `docs/`, check `docs/` for drift before finishing. Skip this check for internal refactors, formatting-only edits, or test-only changes that do not alter observable behavior, contracts, architecture, or workflows.

## Change-to-Docs Mapping

| Changed Area                                                                                                      | Docs Locations to Check                                                                                                                                                                        |
| :---------------------------------------------------------------------------------------------------------------- | :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Services, endpoints, entities, agents, events (`src/Services/**`, `src/BuildingBlocks/**`, `src/Integrations/**`) | `docs/domains/BookWorm/subdomains/<Subdomain>/` (`Catalog`, `Conversational`, `Ordering`, `Platform`, `Reviews`, `Shopping`), `docs/channels/`, `docs/flows/`, `docs/systems/`, `docs/likec4/` |
| Frontend (`src/Clients/**`)                                                                                       | `docs/docs/frontend/`                                                                                                                                                                          |
| Aspire AppHost, infra, CI/CD, auth/RBAC, ops (`src/Aspire/**`, `.github/**`)                                      | `docs/docs/platform/`, `docs/docs/operational/`, `docs/likec4/deployment/`, `docs/docs/arc42/`                                                                                                 |
| Tooling, packages, test setup (`mise.toml`, `Directory.Packages.props`, `Versions.props`, `tests/**`)             | `docs/docs/development/`                                                                                                                                                                       |
| Architectural or cross-cutting decisions                                                                          | `docs/adrs/`, `docs/docs/arc42/`                                                                                                                                                               |

## Workflow

1. **Locate impacted docs**: Search `docs/` for affected service names, routes, message names, topics, config keys, commands, or types.
2. **Reconcile drift**: Update stale prose, contracts, EventCatalog metadata, LikeC4/Mermaid diagrams, or ADRs based on the actual implementation (consult `docs/.agents/skills/` for EventCatalog/LikeC4 conventions).
3. **Validate**: When `docs/` files change, run `bun run check` (and `bun run fitness` if services, messages, channels, specifications, or ownership metadata changed) from `docs/`.
4. **Report**: State in your final response which `docs/` files were updated, or that `docs/` was checked and needed no changes.
