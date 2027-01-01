import {
  type DefaultOptions,
  defaultShouldDehydrateQuery,
  MutationCache,
  QueryCache,
  QueryClient,
} from "@tanstack/react-query";

const isServerEnvironment = () => typeof window === "undefined";

function logQueryClientError(
  kind: "query" | "mutation",
  key: readonly unknown[] | undefined,
  error: unknown,
): void {
  if (error instanceof DOMException && error.name === "AbortError") {
    return;
  }

  const status =
    error && typeof error === "object" && "status" in error
      ? (error as { status?: unknown }).status
      : undefined;

  console.error(`TanStack ${kind} error:`, {
    key,
    status,
    errorName: error instanceof Error ? error.name : "UnknownError",
    errorMessage: error instanceof Error ? error.message : String(error),
  });
}

function makeQueryClient(
  queryOptions?: DefaultOptions["queries"],
): QueryClient {
  return new QueryClient({
    queryCache: new QueryCache({
      onError: (error, query) => {
        logQueryClientError("query", query.queryKey, error);
      },
    }),
    mutationCache: new MutationCache({
      onError: (error, _variables, _context, mutation) => {
        logQueryClientError("mutation", mutation.options.mutationKey, error);
      },
    }),
    defaultOptions: {
      queries: {
        staleTime: 60 * 1000,
        retry: false,
        ...queryOptions,
      },
      dehydrate: {
        shouldDehydrateQuery: (query) =>
          defaultShouldDehydrateQuery(query) ||
          query.state.status === "pending",
      },
    },
  });
}

let browserQueryClient: QueryClient | undefined = undefined;

/**
 * Gets or creates a `QueryClient` instance.
 *
 * Server: always creates a new client per request to avoid sharing state.
 * Browser: reuses a single client instance across renders.
 * @param queryOptions - Optional default TanStack Query options merged on creation.
 * @returns The new server or shared browser `QueryClient` instance.
 */
export function getQueryClient(
  queryOptions?: DefaultOptions["queries"],
): QueryClient {
  if (isServerEnvironment()) {
    return makeQueryClient(queryOptions);
  }

  browserQueryClient ??= makeQueryClient(queryOptions);

  return browserQueryClient;
}
