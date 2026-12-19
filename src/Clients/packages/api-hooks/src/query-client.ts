import {
  type DefaultOptions,
  QueryClient,
  defaultShouldDehydrateQuery,
} from "@tanstack/react-query";

const isServerEnvironment = () => typeof window === "undefined";

function makeQueryClient(
  queryOptions?: DefaultOptions["queries"],
): QueryClient {
  return new QueryClient({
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
 * Gets or creates a QueryClient instance.
 *
 * Server: Always creates a new query client per request (prevents state sharing).
 * Browser: Reuses a single query client instance across renders.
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
