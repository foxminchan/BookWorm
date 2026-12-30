"use client";

import { useCallback, useEffect, useState } from "react";

import { ChevronDown, ChevronUp } from "lucide-react";
import {
  parseAsArrayOf,
  parseAsBoolean,
  parseAsInteger,
  parseAsString,
  useQueryStates,
} from "nuqs";

import type { ListBooksQuery } from "@workspace/types/catalog/books";
import { Button } from "@workspace/ui/components/button";
import {
  Card,
  CardContent,
  CardHeader,
  CardTitle,
} from "@workspace/ui/components/card";
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from "@workspace/ui/components/collapsible";
import { useDebounceCallback } from "@workspace/ui/hooks/useDebounceCallback";
import { PRICE_RANGE } from "@workspace/utils/constants";

import { AuthorsFilter } from "./filters/authors-filter";
import { CategorySelect } from "./filters/category-select";
import { PriceRangeFilter } from "./filters/price-range-filter";
import { PublisherSelect } from "./filters/publisher-select";
import { SearchInput } from "./filters/search-input";

type BooksFiltersProps = Readonly<{
  onFiltersChange: (
    query: Omit<ListBooksQuery, "pageIndex" | "pageSize">,
  ) => void;
}>;

const booksFilterParsers = {
  search: parseAsString.withDefault(""),
  minPrice: parseAsInteger.withDefault(PRICE_RANGE.min),
  maxPrice: parseAsInteger.withDefault(PRICE_RANGE.max),
  orderBy: parseAsString.withDefault("name"),
  isDescending: parseAsBoolean.withDefault(false),
  categoryId: parseAsString,
  authors: parseAsArrayOf(parseAsString).withDefault([]),
  publisherId: parseAsString,
};

export function BooksFilters({ onFiltersChange }: BooksFiltersProps) {
  const [isExpanded, setIsExpanded] = useState(false);
  const [filters, setFilters] = useQueryStates(booksFilterParsers, {
    shallow: true,
  });

  const [searchTerm, setSearchTerm] = useState(filters.search);
  const [priceRange, setPriceRange] = useState<[number, number]>([
    filters.minPrice,
    filters.maxPrice,
  ]);
  const [selectedAuthors, setSelectedAuthors] = useState<string[]>(
    filters.authors,
  );

  // Sync query whenever URL filter state changes
  useEffect(() => {
    const query: Omit<ListBooksQuery, "pageIndex" | "pageSize"> = {
      search: filters.search || undefined,
      minPrice:
        filters.minPrice === PRICE_RANGE.min ? undefined : filters.minPrice,
      maxPrice:
        filters.maxPrice === PRICE_RANGE.max ? undefined : filters.maxPrice,
      orderBy: filters.orderBy,
      isDescending: filters.isDescending,
      categoryId: filters.categoryId ? [filters.categoryId] : undefined,
      authorIds: filters.authors.length > 0 ? filters.authors : undefined,
      publisherId: filters.publisherId ? [filters.publisherId] : undefined,
    };
    onFiltersChange(query);
  }, [
    filters.search,
    filters.minPrice,
    filters.maxPrice,
    filters.orderBy,
    filters.isDescending,
    filters.categoryId,
    filters.authors,
    filters.publisherId,
    onFiltersChange,
  ]);

  const handleSearchChange = useDebounceCallback(
    (term: string) => {
      void setFilters({ search: term || null });
    },
    500,
    { leading: false, trailing: true },
  );

  const handleDebouncedPriceChange = useDebounceCallback(
    (min: number, max: number) => {
      void setFilters({ minPrice: min, maxPrice: max });
    },
    500,
    { leading: false, trailing: true },
  );

  const handleDebouncedAuthorChange = useDebounceCallback(
    (authors: string[]) => {
      void setFilters({ authors: authors.length > 0 ? authors : null });
    },
    500,
    { leading: false, trailing: true },
  );

  const handleAuthorToggle = useCallback(
    (authorId: string) => {
      const newAuthors = selectedAuthors.includes(authorId)
        ? selectedAuthors.filter((id) => id !== authorId)
        : [...selectedAuthors, authorId];
      setSelectedAuthors(newAuthors);
      handleDebouncedAuthorChange(newAuthors);
    },
    [selectedAuthors, handleDebouncedAuthorChange],
  );

  const handlePriceRangeChange = useCallback(
    (newMin: number, newMax: number) => {
      setPriceRange([newMin, newMax]);
      handleDebouncedPriceChange(newMin, newMax);
    },
    [handleDebouncedPriceChange],
  );

  const handleResetFilters = useCallback(() => {
    setSearchTerm("");
    setPriceRange([PRICE_RANGE.min, PRICE_RANGE.max]);
    setSelectedAuthors([]);
    void setFilters(null);
  }, [setFilters]);

  const handleAuthorClear = useCallback(() => {
    setSelectedAuthors([]);
    void setFilters({ authors: null });
  }, [setFilters]);

  return (
    <Collapsible
      open={isExpanded}
      onOpenChange={setIsExpanded}
      render={<Card />}
    >
      <CardHeader>
        <div className="flex items-center justify-between">
          <CardTitle>Filter &amp; Search</CardTitle>
          <CollapsibleTrigger
            render={
              <Button variant="ghost" size="sm" className="h-8 w-8 p-0">
                {isExpanded ? (
                  <ChevronUp className="h-4 w-4" />
                ) : (
                  <ChevronDown className="h-4 w-4" />
                )}
                <span className="sr-only">
                  {isExpanded ? "Collapse" : "Expand"} filters
                </span>
              </Button>
            }
          />
        </div>
      </CardHeader>
      <CollapsibleContent>
        <CardContent>
          <div className="space-y-4">
            <SearchInput
              value={searchTerm}
              onChange={(value) => {
                setSearchTerm(value);
                handleSearchChange(value);
              }}
            />

            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <CategorySelect
                value={filters.categoryId ?? undefined}
                onChange={(value) =>
                  void setFilters({ categoryId: value ?? null })
                }
              />
              <PublisherSelect
                value={filters.publisherId ?? undefined}
                onChange={(value) =>
                  void setFilters({ publisherId: value ?? null })
                }
              />
            </div>

            <AuthorsFilter
              selectedAuthors={selectedAuthors}
              onToggle={handleAuthorToggle}
              onClear={handleAuthorClear}
            />

            <PriceRangeFilter
              min={PRICE_RANGE.min}
              max={PRICE_RANGE.max}
              minPrice={priceRange[0]}
              maxPrice={priceRange[1]}
              onChange={handlePriceRangeChange}
            />

            <Button
              variant="outline"
              size="sm"
              onClick={handleResetFilters}
              className="w-full bg-transparent"
            >
              Reset Filters
            </Button>
          </div>
        </CardContent>
      </CollapsibleContent>
    </Collapsible>
  );
}
