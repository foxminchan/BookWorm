# High-Level Custom Docs Playbook

Use these standards when auditing, rewriting, or creating catalog-wide custom documentation pages (arc42 sections, developer guides, platform reference, operational guides, frontend reference, and retrospectives).

## 1. arc42 Architecture Sections

- **Section 3 (System Context):** Enforce black-box boundary rules. Separate Business Context (domain data flows, external actors) from Technical Context (protocols, channels, formats).
- **Section 4 (Solution Strategy):** Executive summary linking Quality Goals directly to architectural tactics and first-class ADRs.
- **Section 5 (Building Block View):** Static decomposition with selective zoom-in (Level 1 containers, Level 2 components, Level 3 classes only where justified).
- **Section 6 (Runtime View):** Highlight synchronous vs. asynchronous boundaries, retry policies, and failure/compensation paths using external diagram references.
- **Section 7 (Deployment View):** Map trust boundaries, network zones, managed cloud services, and infrastructure nodes (Level 1 overview and Level 2 environment detail).
- **Section 8 (Crosscutting Concepts):** System-wide rules covering Security/Auth, Contracts/Messaging, Validation/Resilience, Observability, AI Governance, and Testing/Change Safety.
- **Section 10 (Quality Requirements):** Measurable quality scenarios (`QS-XX`) paired with an external quality-tree visual.
- **Section 11 & 12 (Risks, Technical Debt & Glossary):** Use structured tables without diagrams for Risks/Technical Debt (consolidating known runtime/contract quirks linked via `[[service|...]]` and `[[command|...]]`), and an alphabetical Ubiquitous Language glossary.

## 2. Developer Guides (`development/`)

- Optimize for time-to-first-run and zero overlap across guides (clearly separate Quickstart vs. Onboarding vs. Deep Getting Started, and Testing Execution vs. Testing Matrix Reference).
- Use `<Steps>` for sequential setup flows, `<Accordion>` for symptom-first troubleshooting (`Symptom -> Likely Cause -> Exact Fix`), and `<Tiles>` for cross-guide navigation.
- Keep CLI/task-runner commands and verification checkpoints (expected URLs and healthy states), but strip deep internal source file paths.

## 3. Platform Reference

- Optimize every page for fast lookup (compact component, protocol, persistence, and default-config tables rather than prose essays).
- Choose visuals intentionally:
  - Use **LikeC4** for model-backed platform topology views sharing entities with the main architecture model.
  - Use **Mermaid `architecture-beta`** for grouped capability topologies (`group`, `service`, `junction`, directional ports `L/R/T/B`, `align row|column`) loaded via `<MermaidFileLoader />`.
- Highlight non-negotiable platform guardrails and local-vs-production differences with `:::note` or `:::warning`.

## 4. Operational Guides & Runbooks (SRE / Cloud / DevOps / SecOps)

- Write strictly for on-call operators working under pressure. Lead with copy-pasteable CLI commands (`bash`, `az`, `azd`, `gh`, `docker`, `curl`) using consistent placeholders (`<RESOURCE_GROUP>`, `<ENV>`, `<SERVICE_NAME>`).
- Strip application-level programmatic noise (code variables, DTOs, exhaustive internal endpoint paths). Refer to services by operational name.
- Standard runbook layout:
  1. **When to Use & Blast Radius** (`<Admonition type="warning">` or `type="danger"` for live traffic/state impact)
  2. **Pre-Flight Check** (1-3 CLI commands to verify context/login/status)
  3. **Procedure** (`<Steps>` with short CLI commands and 1-line explanations)
  4. **Verification** (exact command and expected healthy output)
  5. **Rollback / Escape Hatch** (exact undo command and owning team escalation)
- Ensure day-2 coverage across: Deployment & Rollback, Incident Triage & Health Checks, Observability & Alert Response, Backup/Restore/DR, Secrets & Certificate Rotation, and Scaling/Cost Guardrails.

## 5. Frontend Reference (SA / Frontend Architecture)

- Write architecture-first for architects and frontend engineers. Strip component file paths, prop/hook names, variable names, raw endpoint dumps, and styling utility clutter.
- Cover core architectural pillars: Frontend Topology & Routing (multi-app / multi-zone boundaries), Rendering/Caching/Data Flow, Authentication & Session Boundaries, Client State & Streaming Architecture, Design System/Accessibility Governance, and Performance/Core Web Vitals.
- Use `<LikeC4 />` or `<MermaidFileLoader />` (`architecture-beta` / sequence) externally where visuals clarify edge routing, rendering layers, or auth handoffs.

## 6. Retrospectives & Misc Docs (`misc/`)

- Keep case studies and lessons-learned pages concise and candid (Purpose, Decision Model Overview table, Key Use Cases Applied, What Worked vs. Friction/Trade-offs, Related Docs).
- Never duplicate formal ADR debates or arc42 technical debt tables; extract major undocumented decisions to first-class `adrs/` and cross-link via `[[...]]`.
