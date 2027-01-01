---
name: change-shopping-and-checkout-safely
description: Rules, checkout cleanup gotchas, and pre-merge checklist for BasketAPI, Redis basket storage, and Catalog enrichment. Use when modifying basket endpoints, GetBasketGrpc, PlaceOrderCommand handling, or checkout integration.
---

# Changing Shopping and Checkout Safely

`Shopping` owns mutable pre-order customer `Basket` and `BasketItem` records in `basket-database` (Redis, `basket:{userId}`).

## Gotchas

- **Never persist prices or titles in Redis:** `basket-database` stores only `BookId` and strictly positive `Quantity` (`> 0`). Enrich titles and prices on read via `GetBooksGrpc` (`CatalogAPI`).
- **Missing Catalog book during read enrichment:** If `CatalogAPI` has no record for a stored `BookId` during `GET /api/v1/baskets`, preserve the `BasketItem` and omit unavailable display fields. Never invent prices or mutate Redis on read.
- **Absent baskets return `404 Not Found`:** Never mask a missing `basket:{userId}` as an empty `200 OK` response on HTTP reads, updates, or deletes.
- **Cleanup failure != order or payment failure:** In `PlaceOrderCommand` (partitioned by `OrderId`, `24h` Redis idempotency guard):
  - Returning `false` (key absent) is a deterministic business outcome that emits `BasketDeletedFailedIntegrationEvent` without rolling back the accepted order.
  - Throwing a transient infrastructure exception (e.g., Redis timeout) releases the `24h` `OrderId` guard so Wolverine retries (`50ms / 250ms / 1s`) or DLQ replay (`bookworm.{env}.basket.dead-letter-queue`) can re-attempt deletion.
  - Duplicate `OrderId` deliveries within `24h` immediately re-emit `BasketDeletedCompleteIntegrationEvent` without touching Redis.

## Core Invariants

- **Customer-scoped identity:** Derive `basket:{userId}` strictly from the authenticated Entra ID `ClaimsPrincipal` (`customer` role, `basket_read` / `basket_write` scopes), never from caller-supplied route or body IDs.
- **Full-set replacement:** `UpdateBasket` replaces the entire item collection atomically and requires at least one item.

## Pre-Merge Checklist

- [ ] Verify `GetBasketGrpc` backward compatibility for `OrderAPI` and pure read-time `GetBooksGrpc` degradation.
- [ ] Verify `Basket-Finance` and `Finance-Basket` Pact contracts for `PlaceOrderCommand`, `BasketDeletedCompleteIntegrationEvent`, and `BasketDeletedFailedIntegrationEvent`.
- [ ] Run validation loop: execute `mise run format`, `mise run build`, and `mise run test`. Fix failures and re-run until green.
