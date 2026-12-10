---
trigger: glob
globs: "{docs/**/*.{md,mdx},README.md}"
description: Simplified Technical English (ASD-STE100) writing rules for BookWorm documentation
---

# Simplified Technical English (ASD-STE100)

Apply the [asd-ste100 skill](../../docs/.agents/skills/asd-ste100/SKILL.md) when writing or editing documentation in `docs/` or `README.md`.

## Mode Selection

- **Strict**: Use for runbooks (`**/runbooks/**`), operational procedures, agent/tool descriptions, and safety or invariant warnings where misreading has a direct cost. Enforce all structural rules and consistent terminology (one word, one meaning).
- **STE-flavored**: Use for READMEs, ADRs, arc42 pages, domain overviews, team pages, and service, channel, or flow descriptions. Enforce all structural rules while treating lexical rules as advisory.

## EventCatalog & MDX Preservation

- Preserve YAML frontmatter keys, `[[domain|...]]` / `[[service|...]]` / `[[doc|...]]` cross-references, JSX/MDX components (`<Accordion>`, `<Tiles>`, `<Admonition>`, `:::warning`), code fences, and table structure.

## Verification

- Lint modified files with `python docs/.agents/skills/asd-ste100/scripts/ste-lint.py`:
  - Strict mode: `python docs/.agents/skills/asd-ste100/scripts/ste-lint.py <file>`
  - STE-flavored mode: `python docs/.agents/skills/asd-ste100/scripts/ste-lint.py --disable synonym-rotation <file>`
- Run `bun run check` in `docs/` (`eventcatalog-linter && prettier --check .`) after documentation changes.
