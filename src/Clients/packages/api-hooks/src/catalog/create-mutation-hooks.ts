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
        onSuccess: (data, variables) => {
          queryClient.setQueryData(keys.detail(variables.request.id), data);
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
