---
trigger: glob
globs: "src/Clients/**/*.{ts,tsx,js,jsx}"
description: Frontend conventions for BookWorm's Bun, Turbo, and Next.js workspace
---

# Frontend Development

## Workspace rules

- Use the Bun workspace in [src/Clients](../../src/Clients) instead of `npm` or `pnpm`.
- Run commands from the client monorepo root, for example `bun run lint`, `bun run check-types`, `bun run boundaries`, `bun run test`, `bun run e2e`, and `bun run format`.
- Keep the repo free of conflicting lockfiles; do not introduce `package-lock.json`, `pnpm-lock.yaml`, or `yarn.lock` in this workspace.
- Prefer the existing Turbo structure: `apps/storefront`, `apps/backoffice`, `apps/commerce` (microfrontends via `@vercel/microfrontends`), and shared packages in `packages/*`.

## Delivery conventions

- Follow the existing monorepo boundaries (`turbo boundaries`); shared code belongs in a package, app-specific code belongs in the app.
- Prefer workspace packages such as `@workspace/ui`, `@workspace/api-client`, `@workspace/api-hooks`, `@workspace/auth`, `@workspace/validations`, `@workspace/types`, and `@workspace/utils` over ad hoc duplicated utilities.
- Keep React components small and focused; move reusable logic into shared packages when it is used across apps.
- Preserve the established TypeScript strictness (checked via `@typescript/native`); avoid `any` and prefer typed interfaces, `ts-pattern`, and discriminated unions.
- Use `valibot` and `@formisch/react` for schema validation and forms, `@tanstack/react-query` and `jotai` for server/client state, and `better-auth` for authentication flows.
- Match the current project naming and folder patterns before introducing new conventions.

## Next.js and React guidance

- Follow the existing Next.js 16 App Router patterns and route structure.
- Keep server and client boundaries explicit; do not mix server-only logic into browser components.
- Prefer idiomatic React 19 patterns and keep components accessible by default (`eslint-plugin-jsx-a11y`, `@axe-core/playwright`).
- Reuse shared UI primitives from `@workspace/ui` (Tailwind CSS v4) instead of re-implementing common patterns.
- Guard against heavy client-side rendering when a server-side or cached pattern is already used elsewhere in the app.

## Quality bar

- Favor small, explainable changes over broad refactors.
- Maintain existing styling and Prettier import-ordering patterns used by the repo.
- Validate with the smallest relevant frontend command (Vitest for unit tests, Playwright BDD for E2E, ESLint/tsc for static checks), usually from the client monorepo root.
- When adding a feature, align the implementation with the surrounding app package and shared package conventions before introducing new abstraction layers.
