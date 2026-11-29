---
name: eventcatalog-docs-architect
description: Audit, rewrite, enhance, and govern software architecture documentation hosted in EventCatalog (including arc42 sections, developer/platform/frontend/operational guides, first-class EventCatalog resources, schema examples, and Team Topologies ownership). Use when the user asks to review, clean up, standardize, or generate prompts for EventCatalog docs, domains, services, messages, channels, data stores, agents, entities, flows, diagrams, ADRs, runbooks, or schema examples.
---

# EventCatalog Docs Architect

Audit, rewrite, and standardize EventCatalog and arc42 architecture documentation so it stays clean, graph-connected, noise-free, and valid for both human teams and AI/MCP discovery.

## When to Use

Use this skill when the user asks to:

- Audit, rewrite, or enhance arc42 architecture documentation or custom guides in EventCatalog
- Standardize EventCatalog first-class resources (domains, systems, services, messages, channels, data stores, agents, entities, flows, diagrams, teams, users, ADRs)
- Clean up resource-level docs (ADRs, engineering docs, guides, runbooks)
- Align Schema Explorer usage examples with the repository's real codebase patterns
- Run a whole-catalog hygiene pass (encoding, broken links, table rendering, ownership, linter readiness)
- Craft structured AI prompts to execute any of the documentation passes above

## Universal Hard Rules

Apply these rules across every file edited or created:

1. **Follow EventCatalog's Graph Model:** Preserve valid frontmatter (`id`, `name`, `version`, `summary`, `owners`, `badges`, etc.) and wire explicit relationships across domains, systems, services, agents, messages, channels, data stores, entities, flows, and ADRs. Use inline resource references (`[[service|id]]`, `[[event|id]]`, `[[command|id]]`, `[[query|id]]`, `[[channel|id]]`, `[[entity|id]]`, `[[flow|id]]`, `[[doc|id]]`) instead of plain text or hardcoded URLs.
2. **Use Native EventCatalog MDX Components:** Prefer built-in components over raw HTML or duplicated Markdown tables: `<NodeGraph />`, `<SchemaViewer />`, `<ChannelInformation />`, `<MessageTable />`, `<EntityMap />`, `<AgentTools />`, `<Steps>`, `<Accordion>`, `<AccordionGroup>`, `<Tiles>`, `<Tabs>`, `<CodeGroup>`, `:::note`, `:::warning`, and `<Admonition>`.
3. **External Diagrams Only, Zero Diagram-Type Words in Prose:** Load all custom diagrams via external resource references (`<LikeC4 />` for model-backed architecture views, `<MermaidFileLoader />` for focused topologies, sequences, state lifecycles, or mindmaps). Never inline raw diagram markup in `.mdx`. Give every visual a generic, domain-focused caption and never mention diagram types or tooling names in `.mdx` prose or headings (avoid "Mermaid", "LikeC4", "architecture-beta", "Flowchart", "Sequence Diagram", "State Diagram", "ER Diagram", "C4").
4. **Zero Codebase Paths and Minimal Programmatic Noise:** Strip hardcoded source file paths (`src/...`, `tests/...`), local dev ports, namespaces, and internal class/handler/middleware/variable names from prose and tables. Describe architectural boundaries, contracts, invariants, and operational commands instead.
5. **Eliminate Duplication Across Layers:** Keep cross-cutting strategy, global guides, and technical debt in high-level custom docs. Put service-specific invariants, quirks, and CLI runbooks in resource-level `docs/` next to the owning resource, and cross-link instead of copy-pasting.

## Workflow

Follow this sequence for any documentation audit, rewrite, or prompt-crafting request:

1. **Identify Scope and Load the Right Playbook:** Match the user's target area to the reference files below and read the relevant reference before editing or drafting.

   - High-level custom docs (arc42 sections, Developer Guides, Platform Reference, Operational Guides, Frontend Reference, Retrospectives/Misc): read `references/high-level-docs.md`.
   - EventCatalog resources (Domains, Systems, Services, Messages, Channels/DLQs, Data Stores, Agents, Entities, Diagrams, Flows, Users/Teams, Resource-Level Docs): read `references/eventcatalog-resources.md`.
   - Schema Explorer usage examples (`events/`, `commands/`, `queries/`): read `references/schema-examples.md`.

2. **Audit Before Rewriting:** Inspect existing frontmatter, schemas, diagrams, cross-links, and ownership to catalog drift, missing components, programmatic noise, and overlap with other pages.
3. **Rewrite and Standardize:** Apply the matching template from the reference guide while preserving all accurate domain semantics and runtime facts.
4. **Run the Consistency Verification Checklist:** Verify every item below before finishing:

   - **Table Rendering:** Confirm every Markdown table has balanced columns, blank lines above and below, valid separator rows, and escaped pipes (`\|`) inside any inline resource reference (`[[service\|id]]`) or union type (`string \| null`).
   - **Resource References:** Confirm every `[[type|id]]` reference uses the exact resource type and exact ID of a real resource in the catalog.
   - **No Dead Links:** Confirm zero broken internal links, `<Tile>` hrefs, anchor fragments, or external URLs.
   - **Encoding Hygiene:** Ensure clean UTF-8 without BOM and zero mojibake characters.
   - **Graph and Ownership Integrity:** Verify valid `owners` IDs, complete frontmatter, external diagram references, and zero forbidden diagram-type words or codebase paths.

5. **Report Changes:** End every execution with a concise changelog table summarizing files updated/added, schema or graph fixes, and any unresolved architectural quirks to track in Technical Debt.

## Gotchas

- **Unescaped pipes in Markdown tables:** Inline references like `[[service|order-api]]` inside a table cell will break column alignment unless escaped as `[[service\|order-api]]`.
- **UTF-8 BOM before frontmatter:** A leading BOM breaks YAML frontmatter parsing in EventCatalog and Astro builds. Always write clean UTF-8 (no BOM).
- **Schema drift warnings left unresolved:** When a message doc warns that its `schema.json` omits base fields or mismatches `required` properties, fix the schema file itself (and re-validate examples) instead of leaving stale warning banners.
- **Invented SDK wrappers in schema examples:** Never fabricate ad-hoc HTTP/EventBus snippets. Always inspect the repository's real client/EventBus/gRPC packages first.
- **Duplicating auto-generated views:** Do not draw manual ER diagrams or message lists where EventCatalog's `<EntityMap />`, `<NodeGraph />`, `<MessageTable />`, or `<ChannelInformation />` already stay in sync automatically.
