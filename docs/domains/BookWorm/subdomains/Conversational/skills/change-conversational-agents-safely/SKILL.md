---
name: change-conversational-agents-safely
description: Rules, governance allowlists, routing thresholds, and pre-merge checklist for ChatAPI, MCPServer, and Conversational agents. Use when modifying agent prompts, routing guardrails, tool allowlists, PII middleware, or MCP/A2A contracts.
---

# Changing Conversational Agents Safely

`Conversational` routes storefront requests through privacy-filtered AI agents (`book-agent`, `qa-agent`, `book-catalog-researcher`, `book-recommendation-researcher`) backed by read-only `MCPServer` tools and `RatingAgent` A2A gRPC.

## Gotchas

- **Tool governance is default-deny:** Adding a tool to an agent prompt or `MCPServer` without adding it to that agent's governance allowlist silently blocks or denies it at runtime. `qa-agent` must remain explicitly denied access to Catalog tools.
- **No SQL database or Kafka:** `ChatAPI` and `MCPServer` never mutate backend domain state. AG-UI transcripts live in `chat-session-blob` (`ag-ui/`), preferences in Foundry memory, and research scratchpads are ephemeral container-local files.
- **Client-side basket actions only:** `addToBasket`, `viewBasket`, and `showBasketSummary` execute strictly in the Storefront browser client with explicit user confirmation—never as server-side mutations in `ChatAPI`.
- **`Rating` handoff is terminal and requires one UUID:** `book-agent` may hand off to `rating-agent` only after resolving a single book UUID, and `rating-agent` cannot hand back.
- **Inline sentiment is not a persisted review:** `book-agent` handles emotional book feedback inline and must never imply it saved a Reviews `Feedback` record.

## Routing & Safety Thresholds

- **Input validation:** Truncate prompts `> 2000` chars to `1900` chars and reject prompt-injection patterns before routing (bypassing pure tool-result resume turns).
- **Decision routing & HITL:** In-scope confidence `< 0.5` rejects; route confidence `< 0.6` pauses for HITL disambiguation across `book`, `qa`, and `rating` (normalizing `1`/`book`, `2`/`qa`, `3`/`rating`).
- **Limits & middleware:** Keep Presidio PII middleware (fail-closed), Entra ID `customer` auth (`chatting_read` / `chatting_write`), Entra Agent Identity OBO token exchange (`2m` timeout to `RatingAPI`), `PerUserRateLimit` (`30` limit, `20` per `10s`, queue `5`), and Guardian bounds (`30` turns / `3` retries).

## Pre-Merge Checklist

- [ ] Confirm no backend write clients, SQL databases, or Kafka producers/consumers were added.
- [ ] Update per-agent governance allowlists for any new tools while keeping `qa-agent` denied from Catalog tools.
- [ ] Verify `MCPServer` tool schemas (`search_catalog`, `get_book`, `list_categories`, `list_authors`) match `CatalogAPI` gRPC contracts.
- [ ] Run validation loop: execute `mise run format`, `mise run build`, and `mise run test` (covering validation, `0.5`/`0.6` routing, HITL resume, handoffs, and `chat-session-blob` round-trips). Fix failures and re-run until green.
