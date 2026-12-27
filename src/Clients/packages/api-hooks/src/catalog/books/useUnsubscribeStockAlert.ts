"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import booksApiClient from "@workspace/api-client/catalog/books";

import { catalogKeys } from "../../keys";
import { useMutationFromOptions } from "../../use-mutation-from-options";

export default function useUnsubscribeStockAlert(
  options?: UseMutationOptions<void, Error, string>,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: (bookId) => booksApiClient.unsubscribeStockAlert(bookId),
      onSuccess: (_, bookId) => {
        queryClient.invalidateQueries({
          queryKey: catalogKeys.books.stockAlert(bookId),
        });
      },
    },
    options,
  );
}
