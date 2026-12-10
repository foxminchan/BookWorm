---
trigger: always_on
description: Audit and update docs/ after code changes to prevent documentation drift
---

# Documentation Drift Prevention

After making code, configuration, infrastructure, contract, or workflow changes outside `docs/`, proactively check `docs/` for documentation drift before finishing the task.

This rule exists so the user does not have to prompt a second time to verify `docs/`.

## When to Run the Docs Check

Run a targeted drift check whenever changes affect:

- Public HTTP/gRPC endpoints, API versions, request/response contracts, or error models.
- Integration events, commands, Kafka channels, sagas, or cross-service flows.
- Domain entities, aggregates, AI agents, or service boundaries.
- Frontend apps, routes, microfrontend boundaries, state/auth patterns, or shared packages.
- Aspire AppHost resources, infrastructure, deployment, RBAC, secrets, or observability.
- Developer workflows, build/test commands, architecture rules, or significant package/runtime versions.
- Architectural decisions that introduce, revise, or supersede an ADR.

Skip the docs check for purely internal refactors, formatting-only edits, or test-only changes that do not alter observable behavior, contracts, architecture, or developer workflows.

## Change-to-Docs Mapping

Use the changed areas to locate the relevant documentation under [docs](../../docs):

| Changed Area                                                                                                      | Docs Locations to Check                                                                                                                                                                        |
| :---------------------------------------------------------------------------------------------------------------- | :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Services, endpoints, entities, agents, events (`src/Services/**`, `src/BuildingBlocks/**`, `src/Integrations/**`) | `docs/domains/BookWorm/subdomains/<Subdomain>/` (`Catalog`, `Conversational`, `Ordering`, `Platform`, `Reviews`, `Shopping`), `docs/channels/`, `docs/flows/`, `docs/systems/`, `docs/likec4/` |
| Frontend (`src/Clients/**`)                                                                                       | `docs/docs/frontend/`                                                                                                                                                                          |
| Aspire AppHost, infra, CI/CD, auth/RBAC, ops (`src/Aspire/**`, `.github/**`)                                      | `docs/docs/platform/`, `docs/docs/operational/`, `docs/likec4/deployment/`, `docs/docs/arc42/`                                                                                                 |
| Tooling, packages, test setup (`mise.toml`, `Directory.Packages.props`, `Versions.props`, `tests/**`)             | `docs/docs/development/`                                                                                                                                                                       |
| Architectural or cross-cutting decisions                                                                          | `docs/adrs/`, `docs/docs/arc42/`                                                                                                                                                               |

## Workflow

1. **Identify impacted docs**: Map the modified code to the directories above and search `docs/` for affected service names, routes, message names, topics, config keys, commands, or types.
2. **Reconcile drift**: Update stale prose, tables, contracts, EventCatalog metadata, LikeC4/Mermaid diagrams, or ADRs so `docs/` accurately reflects the codebase.
   - Follow existing EventCatalog MDX frontmatter and formatting conventions (consult `docs/.agents/skills/` when adding or restructuring catalog resources or LikeC4 models).
   - Keep descriptions grounded in the actual implementation; do not document unimplemented behavior or leave broken links/references.
3. **Validate changes**: When any file in `docs/` is modified, run the relevant checks from `docs/`:
   - `bun run check` (`eventcatalog-linter` + `prettier --check .`) or `mise run format:docs` to format.
   - `bun run fitness` (`eventcatalog fitness check`) if services, messages, channels, specifications, or ownership metadata changed.
4. **Report status**: Briefly state in the final response either which `docs/` files were updated or that `docs/` was checked and required no changes.
