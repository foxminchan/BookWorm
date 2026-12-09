---
name: integrate-with-catalog
description: How neighboring domains read Catalog data over gRPC/MCP, handle rating projection compensation, and diagnose search, cache, or cover-image issues. Use when integrating with Catalog or debugging discovery symptoms.
---

# Integrating with Catalog

## Reading Book Data

1. **Checkout and basket pricing (`BasketAPI`, `OrderAPI`):** Call `book.v1.BookGrpcService` (`GetBooksGrpc`, `GetBookDetailsGrpc`), which reads `catalog-database` directly.
2. **AI discovery (`MCPServer`):** Use read-only gRPC discovery calls to `CatalogAPI`. Free-text search embeds via Microsoft Foundry, retrieves candidate IDs from Qdrant, and hydrates authoritative prices, availability, soft-delete filtering, and `1h` cover SAS URLs from PostgreSQL and Blob Storage.

## Gotchas

- **Never use Qdrant or client caches for pricing:** `catalog-vector` is a candidate-ranking projection only; soft-deleted books can linger in Qdrant until the next `5m` `CatalogIngestion` batch, and are filtered only during PostgreSQL hydration.
- **Missing-book compensation:** If `Reviews` sends `FeedbackCreatedIntegrationEvent` for a nonexistent or deleted book, `CatalogAPI` emits `BookUpdatedRatingFailedIntegrationEvent` so `RatingAPI` can revert the orphaned feedback. Missing books on `FeedbackDeletedIntegrationEvent` complete as a no-op.
- **Scheduled vector sync:** `SchedulerService` emits `ProcessVectorBatchIntegrationEvent` every `5m` UTC; exhausted `CatalogIngestion` retries route to `bookworm.{env}.catalog.dead-letter-queue`.

## Triage Procedure for Discovery Symptoms

1. **New or edited book missing from free-text search only (visible in direct lookup/browse):** Diagnose vector ingestion lag (`5m` schedule) — inspect the pending-update queue and `CatalogIngestion` runs.
2. **Stale price or metadata after an update:** Diagnose `catalog-cache` staleness (`30m` detail / `60s` list / `5m` search TTL) — check tag invalidation (`books:list`, `books:search`) and Redis health.
3. **Cover image returns HTTP `403` or `404`:** Diagnose expired `1h` SAS URL or missing blob — check `catalog-blob` URN and SAS generation.
