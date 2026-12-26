"use client";

import { SHOP_ITEMS_PER_PAGE } from "@/config/app-config";
import { useShopData } from "@/features/catalog/shop/useShopData";
import { useShopFilters } from "@/features/catalog/shop/useShopFilters";

import BookGrid from "./book-grid";
import ShopFilters from "./shop-filters";
import ShopToolbar from "./shop-toolbar";

function toggleFilterValue(values: string[], target: string): string[] {
  return values.includes(target)
    ? values.filter((id) => id !== target)
    : [...values, target];
}

export default function ShopPageClient() {
  const {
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
    resetFilters,
    buildFilterUrl,
    isFilterOpen,
    setIsFilterOpen,
  } = useShopFilters();

  const { booksData, categories, publishers, authors, isLoading } = useShopData(
    {
      currentPage,
      priceRange,
      selectedCategories,
      selectedPublishers,
      selectedAuthors,
      searchQuery,
      sortBy,
    },
  );

  const books = Array.isArray(booksData?.items) ? booksData.items : [];
  const totalCount = booksData?.totalCount ?? 0;
  const totalPages = Math.ceil(totalCount / SHOP_ITEMS_PER_PAGE);
  const selectedCategoryName = selectedCategories[0]
    ? (categories?.find((c) => c.id === selectedCategories[0])?.name ??
      undefined)
    : undefined;

  return (
    <div className="container mx-auto grow px-4 py-8">
      <div className="flex flex-col gap-8 md:flex-row">
        <ShopFilters
          priceRange={priceRange}
          setPriceRange={setPriceRange}
          categories={categories}
          selectedCategories={selectedCategories}
          onToggleCategory={(id) =>
            setSelectedCategories(toggleFilterValue(selectedCategories, id))
          }
          publishers={publishers}
          selectedPublishers={selectedPublishers}
          onTogglePublisher={(id) =>
            setSelectedPublishers(toggleFilterValue(selectedPublishers, id))
          }
          authors={authors}
          selectedAuthors={selectedAuthors}
          onToggleAuthor={(id) =>
            setSelectedAuthors(toggleFilterValue(selectedAuthors, id))
          }
          isFilterOpen={isFilterOpen}
          setIsFilterOpen={setIsFilterOpen}
        />

        <section className="grow">
          <ShopToolbar
            searchQuery={searchQuery}
            categoryName={selectedCategoryName}
            onClearSearch={() => setSearchQuery("")}
            totalCount={totalCount}
            itemsPerPage={SHOP_ITEMS_PER_PAGE}
            currentPage={currentPage}
            sortBy={sortBy}
            onSortChange={setSortBy}
            onOpenFilters={() => setIsFilterOpen(true)}
          />

          <BookGrid
            books={books}
            isLoading={isLoading}
            totalPages={totalPages}
            currentPage={currentPage}
            onPageChange={setCurrentPage}
            onClearFilters={resetFilters}
            getPageHref={(page) => buildFilterUrl({ page })}
          />
        </section>
      </div>
    </div>
  );
}
