"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import basketApiClient from "@workspace/api-client/basket/baskets";
import type { CreateBasketRequest } from "@workspace/types/basket";

import { basketKeys } from "../keys";
import { useMutationFromOptions } from "../use-mutation-from-options";

export default function useCreateBasket(
  options?: UseMutationOptions<string, Error, CreateBasketRequest>,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: (request) => basketApiClient.create(request),
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: basketKeys.detail() });
      },
    },
    options,
  );
}
