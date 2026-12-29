"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import webhooksApiClient from "@workspace/api-client/ordering/webhooks";

import { orderingKeys } from "../../keys";
import { useMutationFromOptions } from "../../use-mutation-from-options";

type Variables = {
  deliveryId: string;
  subscriptionId: string;
};

export default function useReplayWebhookDelivery(
  options?: UseMutationOptions<void, Error, Variables>,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: ({ deliveryId }) =>
        webhooksApiClient.replayDelivery(deliveryId),
      onSuccess: (_, { subscriptionId }) => {
        queryClient.invalidateQueries({
          queryKey: orderingKeys.webhooks.deliveries.lists(subscriptionId),
        });
      },
    },
    options,
  );
}
