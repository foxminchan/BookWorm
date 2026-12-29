"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import type {
  RotateWebhookSecretRequest,
  RotateWebhookSecretResponse,
} from "@workspace/types/ordering/webhooks";

import { orderingKeys } from "../../keys";
import { useMutationFromOptions } from "../../use-mutation-from-options";

type Variables = {
  id: string;
  body?: RotateWebhookSecretRequest;
};

export default function useRotateWebhookSecret(
  options?: UseMutationOptions<RotateWebhookSecretResponse, Error, Variables>,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: ({ id, body }) => webhooksApiClient.rotateSecret(id, body),
      onSuccess: (_, { id }) => {
        queryClient.invalidateQueries({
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
