# Schema Explorer Usage Examples Playbook

Use this playbook when auditing, rewriting, or standardizing schema usage examples across `events/`, `commands/`, and `queries/` in EventCatalog.

## Hard Rule: Follow the Main Codebase Only

Before writing or editing any code example, inspect the target repository's real source packages to extract exact imports, types, DI patterns, and invocation conventions:

1. **Messaging / EventBus:** Inspect the repository's shared messaging/chassis library (event record constructors, publisher/consumer abstractions, DI usage).
2. **Frontend / TypeScript Clients:** Inspect the repository's real API client and hook packages (e.g., Axios client wrapper, exported functions, React/TanStack Query hooks).
3. **Backend Typed HTTP Clients:** Inspect the repository's real service-to-service HTTP client approach (e.g., Refit interfaces and DI clients).
4. **gRPC / Protobuf Clients:** Inspect the repository's real gRPC client setup, generated request/response types, and async call conventions.

Never invent new SDK wrappers, ad-hoc `fetch`/`curl` snippets, or fictional helper classes. Match the main codebase verbatim.

## Tech-Stack Mapping by Message Type

- **Async Events (and Broker Commands):** Backend EventBus / messaging library example following the repository's real publisher/consumer conventions.
- **HTTP / REST Commands & Queries (JSON / OpenAPI):** Both Frontend TypeScript (`api-client` + `api-hooks` or equivalent repo package) and Backend typed HTTP client (e.g., Refit) examples matching the codebase.
- **gRPC Commands & Queries (`.proto`):** Native gRPC client example matching the repository's real gRPC setup. Never attach HTTP/Axios/Refit examples to `.proto` messages.

## Uniform 4-Part Example Structure

Format every message's examples consistently for EventCatalog Schema Explorer:

1. **Numbered Scenario Title & Context:** 1-2 realistic domain scenarios (e.g., Standard / Happy Path and Optional Fields / Edge Variant) explaining who triggers the message and why.
2. **Payload Details:** Concise bullet list explaining key fields, IDs, enums, totals, and optional field behavior.
3. **Using This Example:** Runnable, idiomatic code snippets adhering strictly to the codebase-first rules above.
4. **Expected Outcome:** 1-2 sentences stating the expected HTTP/gRPC status code, state transition, or follow-up event.

## Schema Fidelity & Data Hygiene

- Validate every payload and code snippet against the actual `schema.json` or `.proto` file in the same folder (exact property casing, data types, enum values, UUID/ISO-8601 formats, and `required` fields).
- Use realistic, coherent domain data across related messages. Remove placeholder junk (`"string"`, `"foo"`, `"test"`, `"12345"`, `"example@example.com"`).
- Follow the repository's existing EventCatalog storage and frontmatter convention for examples (`examples/` folder, frontmatter references, or MDX tabs) with consistent filenames and language identifiers.
- Remove cross-stack leakage (stray `curl`, `fetch`, Python, or non-codebase snippets).
