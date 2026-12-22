"use client";

import { useCallback, useMemo, useState } from "react";

import {
  createSerializer,
  parseAsArrayOf,
  parseAsInteger,
  parseAsString,
  useQueryStates,
} from "nuqs";

import { PRICE_RANGE } from "@workspace/utils/constants";

export const shopFilterParsers = {
  category: parseAsArrayOf(parseAsString).withDefault([]),
  publisher: parseAsArrayOf(parseAsString).withDefault([]),
  author: parseAsArrayOf(parseAsString).withDefault([]),
  search: parseAsString.withDefault(""),
  sort: parseAsString.withDefault("name"),
  minPrice: parseAsInteger.withDefault(PRICE_RANGE.min),
  maxPrice: parseAsInteger.withDefault(PRICE_RANGE.max),
  page: parseAsInteger.withDefault(1),
};

const serializeShopParams = createSerializer(shopFilterParsers);

function clampPrice(value: number): number {
  return Math.min(PRICE_RANGE.max, Math.max(PRICE_RANGE.min, value));
}

function normalizePriceRange(
  minValue: number,
  maxValue: number,
): [number, number] {
  const min = clampPrice(minValue);
  const max = clampPrice(maxValue);
  return min <= max ? [min, max] : [max, min];
}

/**
 * Manages storefront shop filter, sort, price-range, and pagination state in
 * shallow URL query parameters (`nuqs`), clamping and ordering price bounds automatically.
 * @returns Normalized filter values, filter drawer state, and URL-synced update handlers.
 */
export function useShopFilters() {
  const [filters, setFilters] = useQueryStates(shopFilterParsers, {
    shallow: true,
  });
  const [isFilterOpen, setIsFilterOpen] = useState(false);

  const currentPage = Math.max(1, filters.page);
  const priceRange = useMemo<[number, number]>(
    () => normalizePriceRange(filters.minPrice, filters.maxPrice),
    [filters.minPrice, filters.maxPrice],
  );

  const setCurrentPage = useCallback(
    (page: number) => {
      void setFilters({ page: Math.max(1, page) });
    },
    [setFilters],
  );

  const setPriceRange = useCallback(
    (range: number[]) => {
      const min = range[0] ?? PRICE_RANGE.min;
      const max = range[1] ?? PRICE_RANGE.max;
      const isDefault = min === PRICE_RANGE.min && max === PRICE_RANGE.max;
      void setFilters({
        minPrice: isDefault ? null : clampPrice(min),
        maxPrice: isDefault ? null : clampPrice(max),
        page: 1,
      });
    },
    [setFilters],
  );

  const setSelectedCategories = useCallback(
    (categories: string[]) => {
      void setFilters({
        category: categories.length > 0 ? categories : null,
        page: 1,
      });
    },
    [setFilters],
  );

  const setSelectedPublishers = useCallback(
    (publishers: string[]) => {
      void setFilters({
        publisher: publishers.length > 0 ? publishers : null,
        page: 1,
      });
    },
    [setFilters],
  );

  const setSelectedAuthors = useCallback(
    (authors: string[]) => {
      void setFilters({
        author: authors.length > 0 ? authors : null,
        page: 1,
      });
    },
    [setFilters],
  );

  const setSearchQuery = useCallback(
    (search: string) => {
      void setFilters({
        search: search || null,
        page: 1,
      });
    },
    [setFilters],
  );

  const setSortBy = useCallback(
    (sort: string) => {
      void setFilters({
        sort: sort && sort !== "name" ? sort : null,
        page: 1,
      });
    },
    [setFilters],
  );

  const resetFilters = useCallback(() => {
    void setFilters(null);
  }, [setFilters]);

  const buildFilterUrl = useCallback(
    (overrides: { page?: number } = {}) => {
      return serializeShopParams("/shop", {
        category: filters.category.length > 0 ? filters.category : null,
        publisher: filters.publisher.length > 0 ? filters.publisher : null,
        author: filters.author.length > 0 ? filters.author : null,
        search: filters.search || null,
        sort: filters.sort !== "name" ? filters.sort : null,
        minPrice: priceRange[0] !== PRICE_RANGE.min ? priceRange[0] : null,
        maxPrice: priceRange[1] !== PRICE_RANGE.max ? priceRange[1] : null,
        page: overrides.page ?? currentPage,
      });
    },
    [
      currentPage,
      filters.author,
      filters.category,
      filters.publisher,
      filters.search,
      filters.sort,
      priceRange,
    ],
  );

  return {
    currentPage,
    setCurrentPage,
    priceRange,
    setPriceRange,
    selectedAuthors: filters.author,
    setSelectedAuthors,
    selectedPublishers: filters.publisher,
    setSelectedPublishers,
    selectedCategories: filters.category,
    setSelectedCategories,
    searchQuery: filters.search,
    setSearchQuery,
    sortBy: filters.sort,
    setSortBy,
    resetFilters,
    buildFilterUrl,
    isFilterOpen,
    setIsFilterOpen,
  };
}
