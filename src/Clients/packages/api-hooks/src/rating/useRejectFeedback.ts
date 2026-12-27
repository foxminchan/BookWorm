"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import ratingApiClient from "@workspace/api-client/rating/feedbacks";
import type { RejectFeedbackRequest } from "@workspace/types/rating";

import { ratingKeys } from "../keys";
import { useMutationFromOptions } from "../use-mutation-from-options";

export default function useRejectFeedback(
  options?: UseMutationOptions<void, Error, RejectFeedbackRequest>,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: (request) => ratingApiClient.reject(request),
      onSuccess: (_data, request) => {
        queryClient.invalidateQueries({
          queryKey: ratingKeys.feedbacks.moderationAll(),
        });
        queryClient.invalidateQueries({
          queryKey: ratingKeys.feedbacks.lists(),
        });
        if (request.bookId) {
          queryClient.invalidateQueries({
            queryKey: ratingKeys.feedbacks.summary(request.bookId),
          });
        }
      },
    },
    options,
  );
}
