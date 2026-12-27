"use client";

import type { UseQueryOptions } from "@tanstack/react-query";

import type {
  Feedback,
  ListModerationQueueQuery,
} from "@workspace/types/rating";
import type { PagedResult } from "@workspace/types/shared";

import { useQueryFromOptions } from "../use-query-from-options";
import { feedbackQueries } from "./queries";

export default function useModerationQueue(
  query?: ListModerationQueueQuery,
  options?: Omit<
    UseQueryOptions<PagedResult<Feedback>>,
    "queryKey" | "queryFn"
  >,
) {
  return useQueryFromOptions(feedbackQueries.moderation(query), options);
}
