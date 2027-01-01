---
name: change-catalog-safely
description: Pre-merge workflow, invariants, and gotchas for CatalogAPI and CatalogIngestion. Use when changing Catalog HTTP/gRPC endpoints, PostgreSQL schema, vector indexing triggers, FusionCache keys, or rating event handlers.
---

# Changing Catalog Safely

`Catalog` owns authoritative book metadata, taxonomies (`Author`, `Category`, `Publisher`), pricing, availability, and cover blobs in `catalog-database` (PostgreSQL). It keeps rebuildable projections in `catalog-cache` (Redis/FusionCache) and `catalog-vector` (Qdrant).

## Gotchas

- **Docs assets are not auto-generated:** CI does not regenerate checked-in OpenAPI and SQL schema docs. Update them in the same PR when HTTP contracts or `catalog-database` tables change.
- **Taxonomy delete asymmetry:** Deleting a `Category` or `Publisher` clears the foreign key on books, whereas deleting an `Author` with active books fails (`DeleteBehavior.Restrict`).
- **Missing vector triggers drop edits silently:** `CatalogIngestion` relies on PostgreSQL triggers upserting `(book_id, revision)` into the pending-update queue under advisory lock `740031001` (batch size `200`). Changing searchable columns without updating triggers silently omits edits from Qdrant.
- **Cache DTO drift across rolling deploys:** Changing cached DTO shapes without bumping versioned key prefixes (e.g. `catalog:dashboard:v1`) causes deserialization failures.
- **Rating event double-counting:** `FeedbackCreatedIntegrationEventHandler` and `FeedbackDeletedIntegrationEventHandler` (`AddRating` / `RemoveRating`) are NOT naturally idempotent. Wolverine's eager inbox (`EnableDurableMessaging()`, `IdempotencyStyle.Eager`) prevents duplicate `Envelope.Id` deliveries for `1h` (`KeepAfterMessageHandling`), but duplicates after `1h` or with a new `Envelope.Id` can skew `average_rating` and `total_reviews`.
- **Price bounds:** Enforce `0 <= DiscountPrice <= OriginalPrice` and Entra ID policies (`catalog_read` default, `business_user` mutations, `admin` dashboard/privileged routes).

## Pre-Merge Checklist

- [ ] **Check contracts:** Keep REST (`/api/v1/{books,authors,categories,publishers}`) and gRPC (`book.v1.BookGrpcService`) additive. Update checked-in OpenAPI and SQL docs if changed. Check Pact suites with `RatingAPI` and `SchedulerService`.
- [ ] **Check migrations & triggers:** Use `snake_case` in `catalog-database` EF Core migrations. Keep pending-update triggers and advisory lock `740031001` intact. Plan a full `catalog-vector` rebuild if indexed fields or embedding models changed.
- [ ] **Audit cache invalidation:** Invalidate `book:{id}`, `book:summary:{id}`, `books:list`, and `books:search` on book writes. Bump key versions if DTOs changed.
- [ ] **Run validation loop:** Execute `mise run format`, `mise run build`, and `mise run test`. Fix any warnings or test failures and re-run until green.
