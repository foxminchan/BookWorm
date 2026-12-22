import {
  hashKey,
  type QueryClient,
  type QueryKey,
} from "@tanstack/react-query";

import {
  type ConditionalResponse,
  formatETag,
} from "@workspace/api-client/client";

const etagStores = new WeakMap<QueryClient, Map<string, string>>();

function getStore(queryClient: QueryClient): Map<string, string> {
  let store = etagStores.get(queryClient);
  if (!store) {
    store = new Map<string, string>();
    etagStores.set(queryClient, store);
  }
  return store;
}

/**
 * Retrieves the cached HTTP ETag associated with a query key for the given `QueryClient`.
 * @param queryClient - The TanStack `QueryClient` owning the ETag store.
 * @param queryKey - The query key whose ETag should be looked up.
 * @returns The cached ETag string, or `undefined` if not present.
 */
export function getCachedETag(
  queryClient: QueryClient,
  queryKey: QueryKey,
): string | undefined {
  return etagStores.get(queryClient)?.get(hashKey(queryKey));
}

function setCachedETag(
  queryClient: QueryClient,
  queryKey: QueryKey,
  etag: string | undefined,
): void {
  const key = hashKey(queryKey);
  if (etag) {
    getStore(queryClient).set(key, etag);
  } else {
    etagStores.get(queryClient)?.delete(key);
  }
}

/**
 * Removes the cached HTTP ETag associated with a query key for the given `QueryClient`.
 * @param queryClient - The TanStack `QueryClient` owning the ETag store.
 * @param queryKey - The query key whose cached ETag should be removed.
 */
export function deleteCachedETag(
  queryClient: QueryClient,
  queryKey: QueryKey,
): void {
  etagStores.get(queryClient)?.delete(hashKey(queryKey));
}

/**
 * Executes a conditional GET using `If-None-Match` from the ETag cache (falling back to
 * `previousData.version`). Returns cached data on `304 Not Modified`, or retries
 * unconditionally once if no cached data is present.
 * @param queryClient - The TanStack `QueryClient` holding cached data and ETags.
 * @param queryKey - The query key identifying the cached resource.
 * @param fetcher - Callback performing the conditional request with an optional `ifNoneMatch` header.
 * @param resourceLabel - Human-readable resource name used in error messages.
 * @returns The fresh or cached resource payload.
 * @throws {Error} When a retry still responds with `304 Not Modified` without cached data.
 */
export async function fetchWithETag<T extends { version?: number }>(
  queryClient: QueryClient,
  queryKey: QueryKey,
  fetcher: (options?: {
    ifNoneMatch?: string;
  }) => Promise<ConditionalResponse<T>>,
  resourceLabel: string,
): Promise<T> {
  const previousData = queryClient.getQueryData<T>(queryKey);
  const cachedEtag =
    getCachedETag(queryClient, queryKey) ?? formatETag(previousData?.version);
  const ifNoneMatch = previousData !== undefined ? cachedEtag : undefined;

  const response = await fetcher(ifNoneMatch ? { ifNoneMatch } : undefined);

  if (response.notModified) {
    if (previousData !== undefined) {
      if (response.etag) {
        setCachedETag(queryClient, queryKey, response.etag);
      }
      return previousData;
    }

    const fallback = await fetcher();
    if (fallback.notModified) {
      throw new Error(
        `Received 304 Not Modified for ${resourceLabel} without cached data`,
      );
    }
    setCachedETag(
      queryClient,
      queryKey,
      fallback.etag ?? formatETag(fallback.data.version),
    );
    return fallback.data;
  }

  setCachedETag(
    queryClient,
    queryKey,
    response.etag ?? formatETag(response.data.version),
  );
  return response.data;
}
