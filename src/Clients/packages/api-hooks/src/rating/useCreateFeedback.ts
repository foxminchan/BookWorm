"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import ratingApiClient from "@workspace/api-client/rating/feedbacks";
import type { CreateFeedbackRequest } from "@workspace/types/rating";

import { ratingKeys } from "../keys";
import { useMutationFromOptions } from "../use-mutation-from-options";

export default function useCreateFeedback(
  options?: UseMutationOptions<string, Error, CreateFeedbackRequest>,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: (request) => ratingApiClient.create(request),
      onSuccess: (_, variables) => {
        queryClient.invalidateQueries({
          queryKey: ratingKeys.feedbacks.lists(),
        });
        queryClient.invalidateQueries({
          queryKey: ratingKeys.feedbacks.byBook(variables.bookId),
        });
        queryClient.invalidateQueries({
          queryKey: ratingKeys.feedbacks.summary(variables.bookId),
        });
      },
    },
    options,
  );
}
