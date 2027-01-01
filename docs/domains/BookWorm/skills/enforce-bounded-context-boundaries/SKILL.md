---
name: enforce-bounded-context-boundaries
description: BookWorm cross-domain ownership rules, pre-change boundary gate, prohibited anti-patterns, and CI boundary checks. Use when designing cross-context features, deciding where state lives, adding cross-service calls, or reviewing service dependencies.
---

# Enforcing Bounded-Context Boundaries

BookWorm has six bounded contexts: four Core (`Catalog`, `Shopping`, `Ordering`, `Conversational`), one Supporting (`Reviews`), and one Generic (`Platform`).

## Pre-Change Boundary Gate

Before writing cross-context code, complete this gate:

- [ ] **Identify the authoritative owner:** Check which bounded context owns the state (see matrix below).
- [ ] **Select the explicit versioned contract:** Use REST (`/api/v1/*`), gRPC (`book.v1`, `basket.v1`), MCP (`/mcp`), A2A gRPC, or Confluent Avro Kafka topics (`BookWorm.Contracts`), never shared tables or caches.
- [ ] **Classify downstream copies as derived:** Ensure every local copy (rating summaries, Qdrant vectors, FusionCache entries, Marten `OrderSummary` views) is disposable and rebuildable.

## Authoritative Ownership Matrix

| Bounded Context    | Authoritative Ownership                                                                        | Explicitly Out of Scope                                                 |
| :----------------- | :--------------------------------------------------------------------------------------------- | :---------------------------------------------------------------------- |
| **Catalog**        | Book metadata, taxonomies, pricing, availability, cover blobs, derived search/rating views     | Individual reviews, baskets, accepted order snapshots                   |
| **Shopping**       | Customer-scoped mutable baskets (Redis) and pre-order intent                                   | Accepted orders, order lifecycle state, product master data             |
| **Ordering**       | `Buyer` profiles, `Order` records, locked purchase-time `OrderItem` snapshots, lifecycle state | Mutable baskets, live catalog descriptions, external payment settlement |
| **Reviews**        | Individual `Feedback` documents (Cosmos DB) and AI feedback summaries                          | Authoritative book metadata, Catalog's derived rating summary           |
| **Conversational** | AG-UI session state (`chatting-blob`), routing decisions, agent orchestration                  | Catalog book records, baskets, billing, authoritative orders            |
| **Platform**       | Quartz schedules (`schedulerdb`), notification idempotency (Redis), SMTP submission            | Business records owned by Catalog, Shopping, Ordering, or Reviews       |

## Gotchas

- **No cross-service store access:** Never query or mutate another service's PostgreSQL, Cosmos DB, or Redis store directly, even for read-only enrichment.
- **Derived views are never truth:** Never use Qdrant vectors, FusionCache entries, or Catalog's `average_rating` for checkout pricing or authoritative counts.
- **Operational outcomes != business status:** A Finance saga timeout or SMTP acceptance never proves `Order` completion or customer inbox delivery.
- **Keep jobs and workers free of domain mutations:** Never embed business-state mutations inside Quartz jobs or Notification workers.

## Boundary Verification Loop

Run the relevant CI boundary gates after changes, fix any violations, and re-run until all pass:

- [ ] **Backend architecture:** `tests/BookWorm.ArchTests` (`ArchUnitNET.TUnit`) for service isolation, entity/value-object rules, and handler conventions.
- [ ] **Async contracts:** Pact.NET consumer/provider tests (`tests/pacts/`) and Schema Registry for Kafka Avro compatibility.
- [ ] **gRPC schemas:** `buf lint` and `buf breaking --against lock.binpb` for `book.v1` and `basket.v1`.
- [ ] **Frontend layers:** `bun run boundaries` (`turbo boundaries` in `src/Clients`) for `config` -> `foundation` -> `domain` -> `app`.
