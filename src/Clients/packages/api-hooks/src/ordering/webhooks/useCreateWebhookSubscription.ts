"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import type {
  CreateWebhookSubscriptionRequest,
  CreateWebhookSubscriptionResponse,
} from "@workspace/types/ordering/webhooks";

import { orderingKeys } from "../../keys";
import { useMutationFromOptions } from "../../use-mutation-from-options";

export default function useCreateWebhookSubscription(
  options?: UseMutationOptions<
    CreateWebhookSubscriptionResponse,
    Error,
    CreateWebhookSubscriptionRequest
  >,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: (body) => webhooksApiClient.createSubscription(body),
      onSuccess: () => {
        queryClient.invalidateQueries({
          queryKey: orderingKeys.webhooks.subscriptions.lists(),
        });
      },
    },
    options,
  );
}
