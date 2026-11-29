"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import ordersApiClient from "@workspace/api-client/ordering/orders";

import { basketKeys, orderingKeys } from "../../keys";
import { useMutationFromOptions } from "../../use-mutation-from-options";

export default function useCreateOrder(
  options?: UseMutationOptions<string, Error, string>,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: (basketId) => ordersApiClient.create(basketId),
      onSuccess: () => {
        queryClient.setQueryData(basketKeys.detail(), null);
        queryClient.invalidateQueries({
          queryKey: basketKeys.all,
        });
        queryClient.invalidateQueries({
          queryKey: orderingKeys.orders.lists(),
        });
      },
    },
    options,
  );
}
