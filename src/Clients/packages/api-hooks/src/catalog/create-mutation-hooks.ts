"use client";

import {
  type QueryKey,
  type UseMutationOptions,
  useQueryClient,
} from "@tanstack/react-query";

import type { CatalogEntityClient } from "@workspace/api-client/catalog/create-entity-client";

import { useMutationFromOptions } from "../use-mutation-from-options";

type EntityKeyFactory = {
  lists: () => QueryKey;
  detail: (id: string) => QueryKey;
};

/**
 * Creates `useCreate`, `useUpdate`, and `useDelete` TanStack Query mutation hooks
 * for a catalog entity, keeping list and detail caches synchronized on success.
 * @param client - The catalog entity API client used to execute mutations.
 * @param keys - Query key factory providing `lists()` and `detail(id)` keys.
 * @returns An object containing `useCreate`, `useUpdate`, and `useDelete` hooks.
 */
export function createCatalogMutationHooks<
  TEntity,
  TCreate,
  TUpdate extends { id: string },
>(
  client: CatalogEntityClient<TEntity, TCreate, TUpdate>,
  keys: EntityKeyFactory,
) {
  function useCreate(options?: UseMutationOptions<TEntity, Error, TCreate>) {
    const queryClient = useQueryClient();

    return useMutationFromOptions(
      {
        mutationFn: (request) => client.create(request),
        onSuccess: () => {
          queryClient.invalidateQueries({ queryKey: keys.lists() });
        },
      },
      options,
    );
  }

  function useUpdate(
    options?: UseMutationOptions<TEntity, Error, { request: TUpdate }>,
  ) {
    const queryClient = useQueryClient();

    return useMutationFromOptions(
      {
        mutationFn: ({ request }) => client.update(request),
        onSuccess: (_, variables) => {
          queryClient.invalidateQueries({
            queryKey: keys.detail(variables.request.id),
          });
          queryClient.invalidateQueries({ queryKey: keys.lists() });
        },
      },
      options,
    );
  }

  function useDelete(options?: UseMutationOptions<void, Error, string>) {
    const queryClient = useQueryClient();

    return useMutationFromOptions(
      {
        mutationFn: (id) => client.delete(id),
        onSuccess: (_, id) => {
          queryClient.removeQueries({ queryKey: keys.detail(id) });
          queryClient.invalidateQueries({ queryKey: keys.lists() });
        },
      },
      options,
    );
  }

  return { useCreate, useUpdate, useDelete };
}
