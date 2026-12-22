import { getQueryClient as getSharedQueryClient } from "@workspace/api-hooks/query-client";

/**
 * Returns the storefront `QueryClient` configured with `refetchOnWindowFocus: false`.
 * @returns The shared or newly created TanStack `QueryClient` instance.
 */
export function getQueryClient() {
  return getSharedQueryClient({
    refetchOnWindowFocus: false,
  });
}
