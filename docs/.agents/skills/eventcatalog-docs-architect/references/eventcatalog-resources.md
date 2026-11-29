# EventCatalog First-Class Resources Playbook

Use these standards when auditing, rewriting, or structuring native EventCatalog resources so they stay synchronized with the catalog graph, Linter, and MCP discovery.

## 1. Domains (`domains/`)

- Treat every domain as a DDD Bounded Context: Business Purpose & Out-of-Scope Boundary, Core Responsibilities & Capabilities table, Cross-Domain Interactions (Context Map table noting Upstream/Downstream and Sync/Async), and Ubiquitous Language highlights.
- Maintain a dedicated domain ubiquitous-language file so EventCatalog's `ubiquitous-language.txt` and scoped MCP servers stay accurate.
- Render `<NodeGraph />` and `<EntityMap />` (when entities exist) before adding any custom external diagram.

## 2. Systems & Services (`systems/`, `services/`)

- **Systems:** Define system purpose, parent domain, actors, contained services/agents table, external trust boundaries, and `<NodeGraph />`.
- **Internal Services:** Include Responsibility & Boundary, Service Profile table (Domain, Owner, Runtime Style, Gateway Exposure, Auth Policy, Owned Data Stores, Resilience/Idempotency), `<MessageTable />`, `<NodeGraph />`, `<EntityMap />` (if applicable), and attached spec viewers (`<OpenAPI />` / `<SchemaViewer />`).
- **External / Sidecar Services:** Set `externalSystem: true` where supported. Clearly distinguish upstream provider capabilities from what the system actually invokes at runtime using `:::note` or `:::warning`.

## 3. Messages (`events/`, `commands/`, `queries/`)

- Reconcile `schema.json` or `.proto` files with prose field tables so zero unresolved schema-drift warnings remain.
- Always include `<NodeGraph />` and `<SchemaViewer file="schema.json" title="<Name> schema" maxHeight="500" search="true" />` (or `schema.proto`).
- Wire Command-to-Event trigger mappings in frontmatter where commands emit events.
- **Async Template (Events & Broker Commands):**
  1. Opening Summary (what it signals/requests and what it does not imply)
  2. Overview Table (Bounded Context, Producer, Consumers, Protocol/Format, Channel/Topic, Consumer Dead-Letter Channel, Partition Key, Delivery/Idempotency Guarantee)
  3. Payload Fields & CloudEvents/Envelope Headers
  4. Delivery Guarantees & Error Handling table (duplicates, transient retries, DLQ, compensation)
  5. Related Documentation (`[[type|id]]`) + `<NodeGraph />` + `<SchemaViewer />`
- **Sync Template (HTTP/REST & gRPC Commands/Queries):**
  1. Opening Summary
  2. Overview Table (Bounded Context, Owner Service, Protocol/Format, Gateway Endpoint or gRPC RPC, Auth & Scopes, Idempotency/Concurrency, Rate Limit/Caching, Contract Version)
  3. Request & Response Contract tables (Headers/Params, Body, Success Response)
  4. Behavior & Side Effects (concise behavioral bullets; wrap caveats/quirks in `:::note` or `:::warning`)
  5. Error Responses table (`Status / Code | Condition | Client Recovery Action`)
  6. Related Documentation (`[[type|id]]`) + `<NodeGraph />` + `<SchemaViewer />`

## 4. Channels & Dead-Letter Channels (`channels/`)

- Complete Channels 2.0 frontmatter (`address`, `protocols`, `parameters`, `type` as `topic` | `queue` | `stream`, dead-letter channel reference, `owners`).
- Always include `<ChannelInformation />` and `<NodeGraph />`.
- **Primary Channels:** Purpose & Scope (call out naming exceptions with `:::note`), Channel Specification table, Messages & Participants table, Ordering/Retries/Failure Handling bullets.
- **Dead-Letter Channels (DLQs):** Purpose & Scope, DLQ Profile table (Owning Service, Address, Upstream Source Channels, Routing Triggers, Retention, Replay Safety), and Triage/Replay Guardrails (`:::warning` linking to the operational replay runbook).

## 5. Data Stores (`containers/`)

- Complete frontmatter (`container_type`, `technology`, `authoritative`, `access_mode`, `classification`, `retention`, `owners`, `schemaPath`).
- Explicitly verify and document Primary Writers vs. Readers (`readsFrom` / `writesTo`). If multiple services share a store (such as Redis), document key-prefix/container isolation rules with `:::warning`.
- Include Purpose & Ownership, Data Store Profile table, Logical Data Layout / Key Patterns table, Consistency/Isolation/Security Guardrails, Operational Notes (`<Accordion>`), `<NodeGraph />`, and `<SchemaViewer />` (if DDL/schema attached).

## 6. AI Agents (`agents/`)

- Complete frontmatter with model metadata (LLM provider, model, version), tools, produced/consumed messages, read/written data stores, and domain/flow links.
- Always render `<AgentTools />` and `<NodeGraph />`.
- Structure: Role & Autonomy Boundary (explicit non-goals), Agent Profile & Model Governance table, Tools & Capabilities (`<AgentTools />` + side-effect/access guardrails table), Data/Messaging/Handoff Boundaries (MCP/A2A), and Safety/Privacy/AI Governance (PII redaction, guardrails, token/rate limits with `:::warning`).

## 7. Entities (`entities/`)

- Complete DDD frontmatter (`aggregateRoot`, `identifier`, `properties` with `references` / `referencesIdentifier`) and attach every entity to its owning Domain, System, and Service so Entity Maps and the Global Entity Map auto-generate cleanly.
- Do not draw manual ER diagrams. Only add an external lifecycle visual (`<MermaidFileLoader />`) if the entity has complex multi-step state transitions.
- Structure: Domain Role & Boundary, Entity Profile table (Domain, Service, DDD Role, Identifier Strategy, Persistence Store, Deletion Semantics, Concurrency Control, PII Classification), Business Rules/Constraints table, Domain Invariants & Lifecycle, Relationships & Associated Operations, and `<NodeGraph />`.

## 8. Diagrams & Flows (`diagrams/`, `flows/`)

- **Diagrams:** Only keep/create first-class diagrams that add clarity beyond auto-generated `<NodeGraph />` and `<EntityMap />`. Load externally via `<LikeC4 />` or `<MermaidFileLoader />` with Purpose, Key Takeaways, and Related Resources.
- **Flows:** Replace generic `custom` placeholder steps with typed catalog references (Actor, Service, Agent, Message, Channel, Container, External System). Model both happy paths and critical failure/compensation branches. Include Trigger & Business Outcome, `<NodeGraph />`, Step-by-Step Walkthrough (`<Steps>`), Failure/Retry/Compensation table, and Participating Resources.

## 9. Users & Teams (`users/`, `teams/`)

- Organize teams using **Team Topologies** and **Platform Engineering** principles:
  - **Stream-Aligned Teams** for end-to-end business value streams
  - **Platform Team** for shared chassis, orchestration, gateways, messaging fabric, observability, and cloud infrastructure (_X-as-a-Service_)
  - **Complicated-Subsystem Team** for specialist domains (such as AI/Agent capabilities and vector pipelines)
  - **Enabling Team** for architecture governance, DX, and testing standards (_Facilitating_)
- Document each team's Topology Type, Mission & Out-of-Scope Boundary, Interaction Modes, Owned Assets (`[[type|id]]`), and Working Agreements.
- Cascade `owners:` updates across the entire catalog whenever restructuring teams so zero orphaned or legacy owner IDs remain.

## 10. Resource-Level Docs (`docs/` Attached to Resources)

- **ADRs (`adrs/`):** MADR-aligned structure: Metadata table (Status, Date, Owners, Affected Resources, Related/Superseded ADRs), Context & Problem Statement, Decision Drivers, Options Considered comparison table (`Option | Pros | Cons`), Decision & Consequences (with clear compliance criteria). Mark superseded ADRs with a top `:::warning`.
- **Engineering Docs (`engineers/`):** Bridge architecture to implementation without code dumps. Cover Purpose & Scope, Core Invariants & Design Rules (`:::warning` for traps and known quirks), Boundaries & Guarantees table (Persistence, Messaging, Cache, Concurrency), Safe Change Checklist, and Related Resources.
- **Guides (`guides/`):** Open with Audience & Outcome; use `<Steps>`, tables, and `<Accordion>`; cross-link instead of duplicating.
- **Runbooks (`runbooks/`):** Follow the CLI-first SRE/DevOps/SecOps runbook structure attached directly to the owning service.
