"use client";

import type { createAuthClient as CreateAuthClient } from "better-auth/react";
import { createAuthClient } from "better-auth/react";

export type AppAuthClient = ReturnType<typeof CreateAuthClient>;

export interface CreateAppAuthClientOptions {
  basePath?: string;
  defaultOrigin: string;
}

/**
 * Strips leading and trailing slashes and prefixes a single leading slash when non-empty.
 * @param basePath - Raw base path string to normalize.
 * @returns Normalized path starting with `/`, or `""` when empty.
 */
function normalizeBasePath(basePath: string): string {
  let start = 0;
  let end = basePath.length;
  while (start < end && basePath[start] === "/") {
    start++;
  }
  while (end > start && basePath[end - 1] === "/") {
    end--;
  }
  return start < end ? `/${basePath.slice(start, end)}` : "";
}

/**
 * Creates a Better Auth React client configured for browser and SSR origins.
 * @param options - Configuration specifying optional `basePath` and SSR `defaultOrigin`.
 * @returns The configured Better Auth React client.
 */
export function createAppAuthClient({
  basePath = "",
  defaultOrigin,
}: CreateAppAuthClientOptions): AppAuthClient {
  const normalizedPath = normalizeBasePath(basePath);

  return createAuthClient({
    baseURL:
      globalThis.window === undefined
        ? `${defaultOrigin}${normalizedPath}`
        : `${globalThis.location.origin}${normalizedPath}`,
  });
}
