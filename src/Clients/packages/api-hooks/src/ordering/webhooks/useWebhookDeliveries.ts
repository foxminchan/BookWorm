"use client";

import type { UseQueryOptions } from "@tanstack/react-query";

import type {
  ListWebhookDeliveriesQuery,
  WebhookDelivery,
} from "@workspace/types/ordering/webhooks";
import type { PagedResult } from "@workspace/types/shared";

import { useQueryFromOptions } from "../../use-query-from-options";
import { webhookQueries } from "../queries";

export default function useWebhookDeliveries(
  subscriptionId: string,
  query?: ListWebhookDeliveriesQuery,
  options?: Omit<
    UseQueryOptions<PagedResult<WebhookDelivery>>,
    "queryKey" | "queryFn"
  >,
) {
  return useQueryFromOptions(
    webhookQueries.deliveries(subscriptionId, query),
    options,
  );
}
