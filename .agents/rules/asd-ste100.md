---
trigger: glob
globs: "**/*.{md,mdx}"
description: Simplified Technical English (ASD-STE100) writing rules for BookWorm documentation
---

# Simplified Technical English (ASD-STE100)

Apply the [asd-ste100 skill](../../docs/.agents/skills/asd-ste100/SKILL.md) when writing or editing documentation in `docs/`.

## Mode Selection

- **Strict**: Use for runbooks (`**/runbooks/**`), operational procedures, agent/tool descriptions, and safety or invariant warnings where misreading has a direct cost. Enforce all structural rules and consistent terminology (one word, one meaning).
- **STE-flavored**: Use for READMEs, ADRs, arc42 pages, domain overviews, team pages, and service, channel, or flow descriptions. Enforce all structural rules while treating lexical rules as advisory.

## Structural Rules

- **Active voice**: Name the actor and use an active verb unless the actor is unknown or irrelevant.
- **No semicolons (Rule 8.1)**: Split clauses joined by `;` into separate sentences.
- **Sentence length**: Keep instructions at 20 words or fewer, and descriptions at 25 words or fewer.
- **One instruction per sentence**: Split multi-step sentences; use numbered or bulleted lists for 3 or more steps or conditions.
- **No soft phrasal verbs**: Replace `spin up`, `reach out`, `dive into`, `kick off`, `circle back`, and `touch base` with single plain verbs (`start`, `contact`, `read`, `begin`).
- **No nominalization**: Use verbs instead of noun-plus-verb phrases (`analyze`, not `perform an analysis of`).
- **No marketing adjectives**: Remove `seamless`, `robust`, `cutting-edge`, `effortless`, `blazing-fast`, `world-class`, `state-of-the-art`, and `game-changing`, or replace them with measurable facts.
- **Noun clusters**: Keep stacked noun phrases to 3 words or fewer.
- **Preserve modality**: Keep hedges (`may`, `might`, `could`) intact; never promote a hedge to a certainty or add unstated facts.
- **Simple tenses**: Prefer simple present, simple past, or simple future; keep present perfect only when current relevance is the point.

## EventCatalog & MDX Preservation

- Preserve YAML frontmatter keys, `[[domain|...]]` / `[[service|...]]` / `[[doc|...]]` cross-references, JSX/MDX components (`<Accordion>`, `<Tiles>`, `<Admonition>`, `:::warning`), code fences, and table structure.

## Verification

- Lint modified files with `python docs/.agents/skills/asd-ste100/scripts/ste-lint.py`:
  - Strict mode: `python docs/.agents/skills/asd-ste100/scripts/ste-lint.py <file>`
  - STE-flavored mode: `python docs/.agents/skills/asd-ste100/scripts/ste-lint.py --disable synonym-rotation <file>`
- Run `bun run check` in `docs/` (`eventcatalog-linter && prettier --check .`) after documentation changes.
