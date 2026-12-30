"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import basketApiClient from "@workspace/api-client/basket/baskets";
import type { UpdateBasketRequest } from "@workspace/types/basket";

import { basketKeys } from "../keys";
import { useMutationFromOptions } from "../use-mutation-from-options";

export default function useUpdateBasket(
  options?: UseMutationOptions<void, Error, { request: UpdateBasketRequest }>,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: ({ request }) => basketApiClient.update(request),
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: basketKeys.detail() });
      },
    },
    options,
  );
}
