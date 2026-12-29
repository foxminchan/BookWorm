"use client";

import type { UseQueryOptions } from "@tanstack/react-query";

import type { WebhookSubscription } from "@workspace/types/ordering/webhooks";

import { useQueryFromOptions } from "../../use-query-from-options";
import { webhookQueries } from "../queries";

export default function useWebhookSubscription(
  id: string,
  options?: Omit<UseQueryOptions<WebhookSubscription>, "queryKey" | "queryFn">,
) {
  return useQueryFromOptions(webhookQueries.subscription(id), options);
}
