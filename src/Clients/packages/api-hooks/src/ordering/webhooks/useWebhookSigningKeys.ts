"use client";

import type { UseQueryOptions } from "@tanstack/react-query";

import type { WebhookSigningKeys } from "@workspace/types/ordering/webhooks";

import { useQueryFromOptions } from "../../use-query-from-options";
import { webhookQueries } from "../queries";

export default function useWebhookSigningKeys(
  options?: Omit<UseQueryOptions<WebhookSigningKeys>, "queryKey" | "queryFn">,
) {
  return useQueryFromOptions(webhookQueries.signingKeys(), options);
}
