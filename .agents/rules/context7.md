---
trigger: always_on
---

# Context7-aware development

Use Context7 MCP (`resolve-library-id` → `query-docs`) proactively before making decisions or writing code that depends on external library, framework, SDK, CLI, or cloud service APIs—especially version-sensitive features (e.g., .NET 11, Aspire 17, Next.js 16, React 19, Microsoft Agent Framework, TUnit, EventCatalog).

- Skip Context7 for purely local refactors, formatting, or general language fundamentals.
- Prefer official vendor/framework docs, narrow single-concept queries, and version-specific library IDs when applicable.
- Keep `resolve-library-id` and `query-docs` to at most 3 calls each per question.
- Cite sources (title + URL) when external facts drive a decision. If Context7 has no reliable match, state what you checked and add a quick validation step.
- Never request or echo API keys.
