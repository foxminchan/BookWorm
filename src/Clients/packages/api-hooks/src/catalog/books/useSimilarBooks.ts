"use client";

import { useQuery, type UseQueryOptions } from "@tanstack/react-query";

import booksApiClient from "@workspace/api-client/catalog/books";
import type { Book } from "@workspace/types/catalog/books";

import { catalogKeys } from "../../keys";

export default function useSimilarBooks(
  id: string,
  limit = 4,
  options?: Omit<UseQueryOptions<Book[]>, "queryKey" | "queryFn">,
) {
  return useQuery({
    queryKey: catalogKeys.books.similar(id, limit),
    queryFn: ({ signal }) => booksApiClient.similar(id, limit, signal),
    enabled: Boolean(id) && (options?.enabled ?? true),
    staleTime: 5 * 60 * 1000,
    ...options,
  });
}
