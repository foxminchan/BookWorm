---
name: operate-and-change-platform-safely
description: Integration boundaries, unprefixed topic rules, idempotency, and confidentiality gotchas for SchedulerService and NotificationAPI. Use when modifying Quartz jobs, Kafka notification consumers, email templates, or debugging delivery backlogs.
---

# Operating and Changing Platform Safely

`Platform` provides cross-cutting recurring scheduling (`SchedulerService` + `scheduler-database`) and stateless transactional email delivery (`NotificationAPI` + `SendGridAPI`). The public API Gateway exposes neither service.

## Gotchas

- **Preserve unprefixed topic `scheduler.process-vector-batch`:** `CatalogIngestion` binds directly to the unprefixed topic name. Adding an `{env}` prefix or renaming it breaks scheduled vector indexing silently.
- **`NotificationAPI` has NO SQL database:** It uses Redis solely for FusionCache and a `24h` idempotency guard keyed by `message.Id` + handler name.
- **Trigger/SMTP success != downstream completion:** A completed `ProcessVectorBatchJob` proves only that `SchedulerService` enqueued `ProcessVectorBatchIntegrationEvent` to the PostgreSQL outbox, not that `CatalogIngestion` finished. SMTP acceptance proves only relay handoff, never inbox delivery or `Order.Status`.
- **Blank recipient addresses must skip safely:** `NotificationAPI` must skip `PlaceOrderCommand`, `CompleteOrderCommand`, and `CancelOrderCommand` with null/empty/whitespace recipient emails without throwing or poisoning the queue.
- **Confidentiality in telemetry:** Never log customer email addresses or rendered HTML bodies. Emit only `OrderId`, `MessageId`, counts, timestamps, and sanitized exception types.

## Resilience & Concurrency Rules

- **Quartz jobs:** Keep `[DisallowConcurrentExecution]` and UTC `FireOnceNow` misfire handling so missed intervals coalesce into one catch-up run.
- **Notification retries:** Keep Polly SMTP resilience (`CircuitBreaker`, exponential `Retry` with jitter, `30s` `Timeout`) and Wolverine retries (`50ms / 250ms / 1s`) before routing to `bookworm.{env}.notification.dead-letter-queue`.
- **Secrets:** Keep SMTP credentials, HMAC keys, and connection strings in runtime secrets/parameters, never in source control or job definitions.

## Pre-Merge Checklist

- [ ] Verify `scheduler.process-vector-batch` remains unprefixed and Finance notification commands remain partitioned by `OrderId`.
- [ ] Verify Pact contracts (`Notification-Finance`, `Catalog-Scheduler`) pass.
- [ ] Run validation loop: execute `mise run format`, `mise run build`, and `mise run test`. Fix failures and re-run until green.
