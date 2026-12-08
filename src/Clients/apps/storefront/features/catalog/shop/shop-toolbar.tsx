"use client";

import { Filter, X } from "lucide-react";

import { Badge } from "@workspace/ui/components/badge";
import { Button } from "@workspace/ui/components/button";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@workspace/ui/components/select";

type ShopToolbarProps = {
  searchQuery: string;
  categoryName?: string;
  onClearSearch: () => void;
  totalCount: number;
  itemsPerPage: number;
  currentPage: number;
  sortBy: string;
  onSortChange: (value: string) => void;
  onOpenFilters: () => void;
};

function getHeadingText(searchQuery: string, categoryName?: string): string {
  if (searchQuery) return "Search Results";
  if (categoryName) return `${categoryName} Books`;
  return "Shop All Books";
}

function formatResultsSummary(
  currentPage: number,
  itemsPerPage: number,
  totalCount: number,
): string {
  if (totalCount === 0) return "Showing 0 results";
  const start = (currentPage - 1) * itemsPerPage + 1;
  const end = Math.min(currentPage * itemsPerPage, totalCount);
  const label = totalCount === 1 ? "result" : "results";
  return `Showing ${start}–${end} of ${totalCount} ${label}`;
}

export default function ShopToolbar({
  searchQuery,
  categoryName,
  onClearSearch,
  totalCount,
  itemsPerPage,
  currentPage,
  sortBy,
  onSortChange,
  onOpenFilters,
}: Readonly<ShopToolbarProps>) {
  const headingText = getHeadingText(searchQuery, categoryName);
  const resultsSummary = formatResultsSummary(
    currentPage,
    itemsPerPage,
    totalCount,
  );

  return (
    <section
      className="mb-8 flex flex-col items-start justify-between gap-4 sm:flex-row sm:items-center"
      aria-labelledby="shop-title"
    >
      <div>
        <h1 id="shop-title" className="font-serif text-3xl font-medium">
          {headingText}
        </h1>
        {searchQuery ? (
          <div className="mt-2 flex items-center gap-2">
            <p className="text-muted-foreground text-sm">Search results for</p>
            <Badge
              variant="secondary"
              className="flex items-center gap-1.5 font-normal"
            >
              "{searchQuery}"
              <Button
                variant="ghost"
                size="icon"
                onClick={onClearSearch}
                className="hover:bg-secondary-foreground/10 ml-1 size-6 rounded-full p-0"
                aria-label="Clear search"
              >
                <X className="size-3" aria-hidden="true" />
              </Button>
            </Badge>
            <p className="text-muted-foreground text-sm tabular-nums">
              ({totalCount} {totalCount === 1 ? "result" : "results"})
            </p>
          </div>
        ) : (
          <p className="text-muted-foreground text-sm tabular-nums">
            {resultsSummary}
          </p>
        )}
      </div>

      <div className="flex w-full items-center gap-4 sm:w-auto">
        <Button
          variant="outline"
          size="sm"
          className="flex items-center gap-2 bg-transparent md:hidden"
          onClick={onOpenFilters}
          aria-label="Open filters"
        >
          <Filter className="size-4" aria-hidden="true" /> Filters
        </Button>
        <Select
          value={sortBy}
          onValueChange={(value) => onSortChange(value as string)}
          items={{
            name: "Name (A-Z)",
            "price-low": "Price (Low to High)",
            "price-high": "Price (High to Low)",
            rating: "Rating",
          }}
        >
          <SelectTrigger
            className="w-45 rounded-full"
            aria-label="Sort options"
          >
            <SelectValue placeholder="Sort by" />
          </SelectTrigger>
          <SelectContent>
            <SelectGroup>
              <SelectItem value="name">Name (A-Z)</SelectItem>
              <SelectItem value="price-low">Price (Low to High)</SelectItem>
              <SelectItem value="price-high">Price (High to Low)</SelectItem>
              <SelectItem value="rating">Rating</SelectItem>
            </SelectGroup>
          </SelectContent>
        </Select>
      </div>
    </section>
  );
}
