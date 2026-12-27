"use client";

import { useQuery, type UseQueryOptions } from "@tanstack/react-query";

import booksApiClient from "@workspace/api-client/catalog/books";
import type { StockAlertStatus } from "@workspace/types/catalog/books";

import { catalogKeys } from "../../keys";

export default function useStockAlertStatus(
  id: string,
  options?: Omit<UseQueryOptions<StockAlertStatus>, "queryKey" | "queryFn">,
) {
  return useQuery({
    queryKey: catalogKeys.books.stockAlert(id),
    queryFn: ({ signal }) => booksApiClient.getStockAlertStatus(id, signal),
    enabled: Boolean(id) && (options?.enabled ?? true),
    ...options,
  });
}
