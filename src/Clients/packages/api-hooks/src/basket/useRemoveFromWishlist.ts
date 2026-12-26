"use client";

import { type UseMutationOptions, useQueryClient } from "@tanstack/react-query";

import wishlistApiClient from "@workspace/api-client/basket/wishlist";

import { basketKeys } from "../keys";
import { useMutationFromOptions } from "../use-mutation-from-options";

export default function useRemoveFromWishlist(
  options?: UseMutationOptions<void, Error, string>,
) {
  const queryClient = useQueryClient();

  return useMutationFromOptions(
    {
      mutationFn: (bookId) => wishlistApiClient.remove(bookId),
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: basketKeys.wishlist() });
      },
    },
    options,
  );
}
