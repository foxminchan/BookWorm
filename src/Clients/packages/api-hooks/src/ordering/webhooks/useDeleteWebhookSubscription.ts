"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import webhooksApiClient from "@workspace/api-client/ordering/webhooks";

import { orderingKeys } from "../../keys";
import { useMutationFromOptions } from "../../use-mutation-from-options";

export default function useDeleteWebhookSubscription(
  options?: UseMutationOptions<void, Error, string>,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: (id) => webhooksApiClient.deleteSubscription(id),
      onSuccess: (_, id) => {
        queryClient.removeQueries({
          queryKey: orderingKeys.webhooks.subscriptions.detail(id),
        });
        queryClient.invalidateQueries({
          queryKey: orderingKeys.webhooks.subscriptions.lists(),
        });
      },
    },
    options,
  );
}
