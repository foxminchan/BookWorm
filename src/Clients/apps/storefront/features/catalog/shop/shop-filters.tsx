"use client";

import { useEffect, useState } from "react";

import type { Author } from "@workspace/types/catalog/authors";
import type { Category } from "@workspace/types/catalog/categories";
import type { Publisher } from "@workspace/types/catalog/publishers";
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
} from "@workspace/ui/components/sheet";
import { Slider } from "@workspace/ui/components/slider";
import { PRICE_RANGE } from "@workspace/utils/constants";
import { formatPrice } from "@workspace/utils/format";

import { FilterSection } from "@/features/catalog/shop/filter-section";

type FilterItem = { id: string; name: string };

type ShopFiltersProps = {
  priceRange: number[];
  setPriceRange: (range: number[]) => void;
  categories: Category[] | undefined;
  selectedCategories: string[];
  onToggleCategory: (id: string) => void;
  publishers: Publisher[] | undefined;
  selectedPublishers: string[];
  onTogglePublisher: (id: string) => void;
  authors: Author[] | undefined;
  selectedAuthors: string[];
  onToggleAuthor: (id: string) => void;
  isFilterOpen: boolean;
  setIsFilterOpen: (value: boolean) => void;
};

function toFilterItems(
  items: Array<{ id: string; name: string | null }> | undefined,
): FilterItem[] {
  return (items ?? []).map((item) => ({
    id: item.id,
    name: item.name ?? "",
  }));
}

function PriceRangeFilter({
  priceRange,
  setPriceRange,
}: Readonly<{
  priceRange: number[];
  setPriceRange: (range: number[]) => void;
}>) {
  const [draftRange, setDraftRange] = useState<number[]>(priceRange);
  const minPrice = priceRange[0] ?? PRICE_RANGE.min;
  const maxPrice = priceRange[1] ?? PRICE_RANGE.max;

  useEffect(() => {
    setDraftRange([minPrice, maxPrice]);
  }, [minPrice, maxPrice]);

  return (
    <div>
      <h3 className="mb-2 font-serif font-semibold">Price Range</h3>
      <Slider
        value={draftRange}
        onValueChange={(value) => setDraftRange(value as number[])}
        onValueCommitted={(value) => setPriceRange(value as number[])}
        min={PRICE_RANGE.min}
        max={PRICE_RANGE.max}
        step={PRICE_RANGE.step}
        aria-label="Price range"
        className="mb-2"
      />
      <div className="flex items-center justify-between text-sm text-muted-foreground tabular-nums">
        <span>{formatPrice(draftRange[0] ?? PRICE_RANGE.min)}</span>
        <span>{formatPrice(draftRange[1] ?? PRICE_RANGE.max)}</span>
      </div>
    </div>
  );
}

function FilterControls({
  priceRange,
  setPriceRange,
  categoryItems,
  selectedCategories,
  onToggleCategory,
  publisherItems,
  selectedPublishers,
  onTogglePublisher,
  authorItems,
  selectedAuthors,
  onToggleAuthor,
}: Readonly<{
  priceRange: number[];
  setPriceRange: (range: number[]) => void;
  categoryItems: FilterItem[];
  selectedCategories: string[];
  onToggleCategory: (id: string) => void;
  publisherItems: FilterItem[];
  selectedPublishers: string[];
  onTogglePublisher: (id: string) => void;
  authorItems: FilterItem[];
  selectedAuthors: string[];
  onToggleAuthor: (id: string) => void;
}>) {
  return (
    <>
      <PriceRangeFilter priceRange={priceRange} setPriceRange={setPriceRange} />

      <FilterSection
        title="Category"
        items={categoryItems}
        selectedItems={selectedCategories}
        onToggle={onToggleCategory}
      />

      <FilterSection
        title="Publisher"
        items={publisherItems}
        selectedItems={selectedPublishers}
        onToggle={onTogglePublisher}
      />

      <FilterSection
        title="Author"
        items={authorItems}
        selectedItems={selectedAuthors}
        onToggle={onToggleAuthor}
      />
    </>
  );
}

export default function ShopFilters({
  priceRange,
  setPriceRange,
  categories,
  selectedCategories,
  onToggleCategory,
  publishers,
  selectedPublishers,
  onTogglePublisher,
  authors,
  selectedAuthors,
  onToggleAuthor,
  isFilterOpen,
  setIsFilterOpen,
}: Readonly<ShopFiltersProps>) {
  const categoryItems = toFilterItems(categories);
  const publisherItems = toFilterItems(publishers);
  const authorItems = toFilterItems(authors);

  const filterControls = (
    <FilterControls
      priceRange={priceRange}
      setPriceRange={setPriceRange}
      categoryItems={categoryItems}
      selectedCategories={selectedCategories}
      onToggleCategory={onToggleCategory}
      publisherItems={publisherItems}
      selectedPublishers={selectedPublishers}
      onTogglePublisher={onTogglePublisher}
      authorItems={authorItems}
      selectedAuthors={selectedAuthors}
      onToggleAuthor={onToggleAuthor}
    />
  );

  return (
    <>
      {/* Desktop Sidebar Filters */}
      <aside
        className="hidden w-64 shrink-0 space-y-6 md:block"
        aria-label="Filters"
      >
        <h2 className="sr-only">Filters</h2>
        {filterControls}
      </aside>

      {/* Mobile Filter Sheet */}
      <Sheet open={isFilterOpen} onOpenChange={setIsFilterOpen}>
        <SheetContent side="left" className="overflow-y-auto">
          <SheetHeader>
            <SheetTitle>Filters</SheetTitle>
          </SheetHeader>

          <div className="mt-8 space-y-6 px-4">{filterControls}</div>
        </SheetContent>
      </Sheet>
    </>
  );
}
