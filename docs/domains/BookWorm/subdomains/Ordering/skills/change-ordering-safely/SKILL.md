---
name: change-ordering-safely
description: Pre-merge checklist, checkout snapshot invariants, Redis lock gotchas, and Order vs. Finance saga boundaries. Use when modifying OrderAPI, OrderOrchestration, Marten projections, or checkout/order-lifecycle contracts.
---

# Changing Ordering Safely

`Ordering` owns durable purchase records (`Buyer`, `Order`, `OrderItem`) in `order-database` (PostgreSQL + Marten + Wolverine) and coordinates post-checkout orchestration in `OrderOrchestration` (`finance-taskhub`).

## Gotchas

- **Never flush `order-cache` Redis broadly:** `order-cache` holds active HTTP idempotency markers (`{METHOD}:{PATH}:{Request-Id}`, `3600s` TTL) and buyer creation locks (`order-create:{userId}`, `60s` TTL) alongside FusionCache entries. Broad flushes expose concurrent checkouts to duplicate orders.
- **Do not conflate soft-delete or saga timeout with `Order.Status = Cancelled`:** `DeleteBasketFailedCommand` sets `IsDeleted = true` while leaving `Status` as `New`. `OrderOrchestration` timeout exhaustion (`MaxAttempts: 3` at `30m` intervals) cancels only the `finance-taskhub` orchestration and emits `CancelOrderCommand` to `NotificationAPI`.
- **Duplicate `Request-Id` returns `409 Conflict`:** It does NOT replay a cached response body. Unhandled exceptions or `>= 500` responses clear the idempotency marker so clients can retry.
- **Keep Marten projections read-only:** `OrderSummary` and `OrderSummaryView` (`DaemonLockId = 44444`) never replace the authoritative `Order` aggregate.

## Core Invariants

- **Deterministic checkout snapshot:** `POST /api/v1/orders` reads the basket via `GetBasketGrpc` and resolves each distinct `BookId` via `GetBooksGrpc` (returning `404 Not Found` if any book is missing). It locks `PriceSale ?? Price` onto each `OrderItem` and stores the sum as the immutable order total.
- **Terminal status immutability:** Only explicit HTTP commands (`POST /api/v1/orders`, `PATCH .../complete`, `PATCH .../cancel`) transition `Order.Status` (`New` -> `Completed` | `Cancelled`). Terminal states never reopen or switch.
- **Privacy & auth:** Preserve Entra ID `customer` / `admin` policies (`ordering_read`, `ordering_write`, admin-only delete/summary) and `PerUserRateLimit`. Keep buyer street addresses out of logs and error payloads. Correlate by `OrderId`.

## Pre-Merge Checklist

- [ ] Update OpenAPI v1 metadata (`/api/v1/orders`, `/api/v1/buyers`, `/api/v1/dashboard`) and verify `GetBasketGrpc` (`BasketAPI`) and `GetBooksGrpc` (`CatalogAPI`) compatibility.
- [ ] Keep outbound Avro events (`UserCheckedOutIntegrationEvent`, `OrderStatusChangedToCompleteIntegrationEvent`, `OrderStatusChangedToCancelIntegrationEvent`) and inbound cleanup commands partitioned by `OrderId`, and verify `Ordering-Finance` / `Finance-Ordering` Pact suites.
- [ ] Verify `snake_case` migrations in `order-database`, Marten stream compatibility, `Request-Id` / `order-create:{userId}` Redis guards, and Wolverine durable messaging (`EnableDurableMessaging()`, `IdempotencyStyle.Eager`, `1h` `KeepAfterMessageHandling`).
- [ ] Run validation loop: execute `mise run format`, `mise run build`, and `mise run test`. Fix failures and re-run until green.
