[![BookWorm Documentation](https://github.com/foxminchan/BookWorm/actions/workflows/docs.yml/badge.svg)](https://github.com/foxminchan/BookWorm/actions/workflows/docs.yml)

# BookWorm Architecture Catalog

This directory contains the living architecture documentation for BookWorm, built with [EventCatalog](https://www.eventcatalog.dev/). It describes the business domains, systems, services, flows, message contracts, and operational guardrails that shape the platform.

This catalog serves product, engineering, platform, and operations teams by providing a shared view of the business model, ownership boundaries, and integration contracts.

> [!TIP]
> Looking to run the BookWorm application instead of the documentation site? Follow the root [BookWorm README](../README.md) or [Local Quickstart](https://foxminchan.github.io/BookWorm/docs/custom/development/000-local-quickstart).

## What this repository documents

BookWorm organizes its capabilities around six bounded contexts:

- **Catalog:** Source of truth for books, pricing, availability, and discovery metadata
- **Shopping:** Basket and checkout behavior before Ordering accepts a purchase
- **Ordering:** Lifecycle and status of accepted orders
- **Reviews:** Customer feedback and rating projections
- **Conversational:** AI-assisted customer experiences
- **Platform:** Shared infrastructure, notifications, and scheduled work

The `domains/BookWorm/` directory holds the domain model. Technical architecture and message contracts live under `systems/`, `channels/`, `flows/`, `teams/`, `users/`, and subdomain `services/` directories.

## Quick start

### Prerequisites

- **Node.js `>= 26`** and **Bun `1.4.5`** (install pinned versions from the repo root with `mise install`).
- Run all commands below from the `docs/` directory.

### Run the catalog locally

```sh
bun install
bun run dev
```

When the dev server starts, open `http://localhost:3000/BookWorm` in your browser to check that the catalog renders.

### Common commands

| Command           | Purpose                                       | When to run                                           |
| :---------------- | :-------------------------------------------- | :---------------------------------------------------- |
| `bun run dev`     | Start the local EventCatalog dev server       | While authoring or reviewing docs                     |
| `bun run build`   | Build the static site and check all links     | Before opening a PR with doc changes                  |
| `bun run check`   | Run `eventcatalog-linter` and `bun fmt` rules | Before every commit touching `docs/`                  |
| `bun run lint`    | Run `eventcatalog-linter` only                | Quick check of frontmatter and schemas                |
| `bun run format`  | Format all docs with `bun fmt`                | After editing `.mdx`, `.md`, or `.json` files         |
| `bun run fitness` | Run architecture fitness rules                | When changing services, messages, channels, or owners |
| `bun run editor`  | Start the visual EventCatalog editor          | Optional visual editing of catalog resources          |

## Documentation map

| Area                               | Purpose                                                                 |
| :--------------------------------- | :---------------------------------------------------------------------- |
| `README.md`                        | Documentation workspace onboarding and authoring commands               |
| `docs/`                            | Custom guides, arc42 architecture, platform, frontend, and ops runbooks |
| `adrs/`                            | Whole-system Architecture Decision Records (ADRs)                       |
| `proposals/`                       | Whole-system Architecture Proposals                                     |
| `likec4/`                          | LikeC4 architecture models and views                                    |
| `domains/BookWorm/`                | Strategic domain overview and business context                          |
| `domains/BookWorm/docs/`           | Getting-started and domain-level guidance                               |
| `domains/BookWorm/subdomains/`     | Domain-by-domain architecture details                                   |
| `systems/`                         | Project-level system documentation                                      |
| `flows/`                           | End-to-end journeys and process diagrams                                |
| `channels/`                        | Event and message channel definitions                                   |
| `teams/` and `users/`              | Ownership and actor metadata                                            |
| `fitness/`                         | Architecture validation rules and checks                                |
| `public/`, `components/`, `pages/` | Catalog UI customization and local presentation layers                  |

## Reading guide

### If you are new to the system

1. [BookWorm Documentation Home](https://foxminchan.github.io/BookWorm/docs/custom) — Role-based entry point and Diátaxis documentation map.
2. [Run BookWorm Locally](https://foxminchan.github.io/BookWorm/docs/custom/development/000-local-quickstart) — Shortest path to run BookWorm locally.
3. [BookWorm Project Guide](https://foxminchan.github.io/BookWorm/docs/domains/bookworm/1.0.0/guides/getting-started) — Top-down domain architecture reading path.
4. [BookWorm Domain Overview](https://foxminchan.github.io/BookWorm/docs/domains/bookworm/1.0.0) — Whole-system domain overview.

### If you are changing a system or service

Read the owning domain and specific system page first, then inspect:

- The service contract pages and relevant commands, events, or queries
- The ADRs for architectural decisions
- The runbooks under `docs/operational/` for operational failure handling

### If you are assessing ownership or boundaries

Check the domain, team, and service metadata together with the documented invariants. BookWorm keeps context ownership explicit so changes do not silently cross business boundaries.

## Maintaining this catalog

This catalog follows a **docs-as-code** workflow aligned with code releases:

1. **Assign ownership:** Every custom doc and resource must declare valid `owners` in its frontmatter.
2. **Edit in passes:** Check technical accuracy, completeness (prerequisites, expected outcomes, next steps), structure (scannable headings, escape hatches), and clarity/brevity. See [Documentation Style and Maintenance Guide](https://foxminchan.github.io/BookWorm/docs/custom/development/011-documentation-guide).
3. **Update alongside code:** When a PR changes a business capability, contract, or operational procedure, update the owning docs in the same PR.
4. **Check locally:** Run `bun run check` (and `bun run fitness` / `bun run build` when contracts, owners, or links change) before marking a PR ready.

## Contribution guidance

Keep documentation concrete, scannable, and decision-oriented:

- Lead with the document's goal, target audience, and prerequisites.
- State business purpose, ownership, and explicit boundaries.
- Match contract and message names to the implemented code.
- Provide copy-pastable commands with `<PLACEHOLDER>` markers and expected outcomes.
- Avoid vague placeholders, duplicated explanations across layers, or unverified assumptions.

## Troubleshooting catalog issues

- **Broken resource link (`[[type|id]]`):** Check that the resource type (`doc`, `service`, `domain`, `flow`, `team`, `adr`) and exact `id` or slug exist. Run `bun run build` to check all links.
- **Broken Markdown table layout:** If a table cell contains `[[type|id]]` or a union type, escape the pipe as `\|` (for example, `[[team\|platform-engineering-team]]`).
- **Frontmatter parse failure:** Save `.mdx` files as clean UTF-8 without a byte order mark (BOM).
- **Broken `<Steps>` numbering:** Do not nest Markdown bullet or numbered lists inside `<Step>` blocks, because EventCatalog splits steps on `<li>` tags. Use short paragraphs inside `<Step>` instead.
- **Formatting check failure:** Run `bun run format` from `docs/`, then re-run `bun run check`.

## Architecture fitness and quality checks

BookWorm uses EventCatalog fitness rules to check service ownership and message schemas. They also ensure operationally sensitive data stores have only one documented writer.

```sh
bun run fitness
```

The command writes the latest results to `.eventcatalog/fitness/results.json`.

## Feedback

Found an inaccuracy or unclear guide? Use the **Edit this page** link at the bottom of any published catalog page or [open a GitHub issue](https://github.com/foxminchan/BookWorm/issues/new/choose).

## License

This catalog uses EventCatalog to document BookWorm's architecture and business decisions. The repository's code and documentation use the project license in the root of the source repository.
