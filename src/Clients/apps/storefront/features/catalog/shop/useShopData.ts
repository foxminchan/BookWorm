"use client";

import useAuthors from "@workspace/api-hooks/catalog/authors/useAuthors";
import useBooks from "@workspace/api-hooks/catalog/books/useBooks";
import useCategories from "@workspace/api-hooks/catalog/categories/useCategories";
import usePublishers from "@workspace/api-hooks/catalog/publishers/usePublishers";

import { SHOP_ITEMS_PER_PAGE } from "@/config/app-config";
import { getShopSortParams } from "@/lib/pattern";

type UseShopDataParams = {
  currentPage: number;
  priceRange: number[];
  selectedCategories: string[];
  selectedPublishers: string[];
  selectedAuthors: string[];
  searchQuery: string;
  sortBy: string;
};

/**
 * Fetches paginated catalog books along with categories, publishers, and authors
 * for the storefront shop page using the active filter and sort state.
 * @param params - Active pagination, price range, taxonomy filter, search, and sort values.
 * @returns Books, filter option lists, and combined loading flags.
 */
export function useShopData({
  currentPage,
  priceRange,
  selectedCategories,
  selectedPublishers,
  selectedAuthors,
  searchQuery,
  sortBy,
}: UseShopDataParams) {
  const sortParams = getShopSortParams(sortBy);

  const { data: booksData, isLoading: isLoadingBooks } = useBooks({
    pageIndex: currentPage,
    pageSize: SHOP_ITEMS_PER_PAGE,
    categoryId: selectedCategories.length > 0 ? selectedCategories : undefined,
    publisherId: selectedPublishers.length > 0 ? selectedPublishers : undefined,
    authorIds: selectedAuthors.length > 0 ? selectedAuthors : undefined,
    search: searchQuery || undefined,
    minPrice: priceRange[0],
    maxPrice: priceRange[1],
    orderBy: sortParams.orderBy,
    isDescending: sortParams.isDescending,
  });

  const { data: categories } = useCategories();
  const { data: publishers } = usePublishers();
  const { data: authors } = useAuthors();

  return {
    booksData,
    categories,
    publishers,
    authors,
    isLoading: isLoadingBooks,
  };
}
