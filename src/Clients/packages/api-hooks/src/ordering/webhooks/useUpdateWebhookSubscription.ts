"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import type {
  UpdateWebhookSubscriptionRequest,
  WebhookSubscription,
} from "@workspace/types/ordering/webhooks";

import { orderingKeys } from "../../keys";
import { useMutationFromOptions } from "../../use-mutation-from-options";

type Variables = {
  id: string;
  body: UpdateWebhookSubscriptionRequest;
};

export default function useUpdateWebhookSubscription(
  options?: UseMutationOptions<WebhookSubscription, Error, Variables>,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: ({ id, body }) =>
        webhooksApiClient.updateSubscription(id, body),
      onSuccess: (updated) => {
        queryClient.setQueryData(
          orderingKeys.webhooks.subscriptions.detail(updated.id),
          updated,
        );
        queryClient.invalidateQueries({
          queryKey: orderingKeys.webhooks.subscriptions.lists(),
        });
      },
    },
    options,
  );
}
