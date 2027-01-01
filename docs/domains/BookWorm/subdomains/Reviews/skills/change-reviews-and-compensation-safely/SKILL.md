---
name: change-reviews-and-compensation-safely
description: Rules, compensation gotchas, and pre-merge checklist for RatingAPI, RatingAgent, and Cosmos DB feedback persistence. Use when modifying feedback endpoints, rating events, compensation handlers, or AI review summarization.
---

# Changing Reviews and Compensation Safely

`Reviews` owns individual customer `Feedback` documents in `rating-database` (Azure Cosmos DB, partitioned by `/bookId`) and hosts `RatingAgent` for read-only AI review summaries.

## Gotchas

- **Never emit `FeedbackDeletedIntegrationEvent` during compensation:** When `CatalogAPI` rejects a missing book via `BookUpdatedRatingFailedIntegrationEvent`, `RatingAPI` must use the revert path to delete the orphaned feedback. Do not emit `FeedbackDeletedIntegrationEvent`, or `CatalogAPI` will receive a spurious decrement.
- **`DELETE` vs. compensation missing-record behavior:** `DELETE /api/v1/feedbacks/{id}` (admin-only) must return `404 Not Found` for missing IDs (never `204`), whereas compensation delete on an already-absent record completes as a no-op.
- **Post-commit event publication only:** Publish `FeedbackCreatedIntegrationEvent` and `FeedbackDeletedIntegrationEvent` only after the Cosmos DB write commits, never speculatively before persistence.
- **AI summaries are non-authoritative:** `RatingAgent` (`GET /api/v1/feedbacks/{id}/summarize` or A2A gRPC from `ChatAPI` with `read` policy / `rating_read` scope) runs behind Presidio PII middleware and never mutates `rating-database` or `catalog-database`.

## Core Invariants

- **Validation & PII:** Enforce integer ratings `0`–`5` inclusive at request validation and domain construction. Keep reviewer names tagged as PII for automatic log redaction.
- **Persistence & caching:** Preserve `/bookId` partitioning, Cosmos DB ETag optimistic concurrency, and `10m` `rating-cache` FusionCache invalidation tagged by `BookId` on create, delete, and compensation.

## Pre-Merge Checklist

- [ ] Verify `/bookId` partition key, ETag concurrency, and `BookId` cache-tag invalidation on all write/compensation paths.
- [ ] Keep Wolverine durable messaging (`EnableDurableMessaging()` with `opts.Durability.IdempotencyLease = TimeSpan.FromMinutes(5)` in Cosmos DB) on `BookUpdatedRatingFailedIntegrationEvent` and verify `Rating-Catalog` / `Catalog-Rating` Pact contracts.
- [ ] Preserve `PerUserRateLimit`, `admin` delete policy, and Entra Agent Identity OBO token exchange for A2A gRPC.
- [ ] Run validation loop: execute `mise run format`, `mise run build`, and `mise run test`. Fix failures and re-run until green.
