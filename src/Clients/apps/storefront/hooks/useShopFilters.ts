"use client";

import { useEffect, useState } from "react";

import { useSearchParams } from "next/navigation";

import { PRICE_RANGE } from "@workspace/utils/constants";

function parsePageParam(pageParam: string | null): number {
  if (!pageParam) return 1;
  const parsed = Number.parseInt(pageParam, 10);
  return Number.isNaN(parsed) || parsed < 1 ? 1 : parsed;
}

function parsePriceParam(value: string | null, fallback: number): number {
  if (value === null || value === "") return fallback;
  const parsed = Number.parseInt(value, 10);
  if (Number.isNaN(parsed)) return fallback;
  return Math.min(PRICE_RANGE.max, Math.max(PRICE_RANGE.min, parsed));
}

function parsePriceRange(
  minParam: string | null,
  maxParam: string | null,
): [number, number] {
  const min = parsePriceParam(minParam, PRICE_RANGE.min);
  const max = parsePriceParam(maxParam, PRICE_RANGE.max);
  return min <= max ? [min, max] : [max, min];
}

export function useShopFilters() {
  const searchParams = useSearchParams();
  const [currentPage, setCurrentPage] = useState(() =>
    parsePageParam(searchParams.get("page")),
  );
  const [priceRange, setPriceRange] = useState<number[]>(() =>
    parsePriceRange(
      searchParams.get("minPrice"),
      searchParams.get("maxPrice"),
    ),
  );
  const [selectedAuthors, setSelectedAuthors] = useState<string[]>(() => {
    const authorParam = searchParams.get("author");
    return authorParam ? [authorParam] : [];
  });
  const [selectedPublishers, setSelectedPublishers] = useState<string[]>(() => {
    const publisherParam = searchParams.get("publisher");
    return publisherParam ? [publisherParam] : [];
  });
  const [selectedCategories, setSelectedCategories] = useState<string[]>(() => {
    const categoryParam = searchParams.get("category");
    return categoryParam ? [categoryParam] : [];
  });
  const [searchQuery, setSearchQuery] = useState<string>(
    () => searchParams.get("search") ?? "",
  );
  const [sortBy, setSortBy] = useState(
    () => searchParams.get("sort") ?? "name",
  );
  const [isFilterOpen, setIsFilterOpen] = useState(false);

  const searchParamsKey = searchParams.toString();

  useEffect(() => {
    const categoryParam = searchParams.get("category");
    const publisherParam = searchParams.get("publisher");
    const authorParam = searchParams.get("author");
    const searchParam = searchParams.get("search");
    const sortParam = searchParams.get("sort");

    setSelectedCategories(categoryParam ? [categoryParam] : []);
    setSelectedPublishers(publisherParam ? [publisherParam] : []);
    setSelectedAuthors(authorParam ? [authorParam] : []);
    setSearchQuery(searchParam ?? "");
    setSortBy(sortParam ?? "name");
    setCurrentPage(parsePageParam(searchParams.get("page")));
    setPriceRange(
      parsePriceRange(
        searchParams.get("minPrice"),
        searchParams.get("maxPrice"),
      ),
    );
  }, [searchParamsKey, searchParams]);

  return {
    currentPage,
    setCurrentPage,
    priceRange,
    setPriceRange,
    selectedAuthors,
    setSelectedAuthors,
    selectedPublishers,
    setSelectedPublishers,
    selectedCategories,
    setSelectedCategories,
    searchQuery,
    setSearchQuery,
    sortBy,
    setSortBy,
    isFilterOpen,
    setIsFilterOpen,
  };
}
