"use client";

import type { UseQueryOptions } from "@tanstack/react-query";

import type { Wishlist } from "@workspace/types/basket";

import { useQueryFromOptions } from "../use-query-from-options";
import { basketQueries } from "./queries";

export default function useWishlist(
  options?: Omit<UseQueryOptions<Wishlist>, "queryKey" | "queryFn">,
) {
  return useQueryFromOptions(basketQueries.wishlist(), options);
}
