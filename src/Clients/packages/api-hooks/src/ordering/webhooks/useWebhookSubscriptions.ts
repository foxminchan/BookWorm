"use client";

import type { UseQueryOptions } from "@tanstack/react-query";

import type {
  ListWebhookSubscriptionsQuery,
  WebhookSubscription,
} from "@workspace/types/ordering/webhooks";
import type { PagedResult } from "@workspace/types/shared";

import { useQueryFromOptions } from "../../use-query-from-options";
import { webhookQueries } from "../queries";

export default function useWebhookSubscriptions(
  query?: ListWebhookSubscriptionsQuery,
  options?: Omit<
    UseQueryOptions<PagedResult<WebhookSubscription>>,
    "queryKey" | "queryFn"
  >,
) {
  return useQueryFromOptions(webhookQueries.subscriptions(query), options);
}
