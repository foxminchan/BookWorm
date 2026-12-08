"use client";

import { useRouter } from "next/navigation";

import { PRICE_RANGE } from "@workspace/utils/constants";

import { SHOP_ITEMS_PER_PAGE } from "@/config/app-config";
import { useShopData } from "@/hooks/useShopData";
import { useShopFilters } from "@/hooks/useShopFilters";

import BookGrid from "./book-grid";
import ShopFilters from "./shop-filters";
import ShopToolbar from "./shop-toolbar";

export default function ShopPageClient() {
  const router = useRouter();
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
    sortBy,
    setSortBy,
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

  const buildFilterUrl = ({
    cats = selectedCategories,
    pubs = selectedPublishers,
    auths = selectedAuthors,
    page = 1,
    search = searchQuery,
    sort = sortBy,
    range = priceRange,
  }: {
    cats?: string[];
    pubs?: string[];
    auths?: string[];
    page?: number;
    search?: string;
    sort?: string;
    range?: number[];
  } = {}) => {
    const params = new URLSearchParams();
    if (cats[0]) params.set("category", cats[0]);
    if (pubs[0]) params.set("publisher", pubs[0]);
    if (auths[0]) params.set("author", auths[0]);
    if (search) params.set("search", search);
    if (sort && sort !== "name") params.set("sort", sort);
    const min = range[0] ?? PRICE_RANGE.min;
    const max = range[1] ?? PRICE_RANGE.max;
    if (min !== PRICE_RANGE.min || max !== PRICE_RANGE.max) {
      params.set("minPrice", String(min));
      params.set("maxPrice", String(max));
    }
    params.set("page", String(page));
    return `/shop?${params.toString()}`;
  };

  const handleToggleCategory = (categoryId: string) => {
    const updated = selectedCategories.includes(categoryId)
      ? selectedCategories.filter((id) => id !== categoryId)
      : [...selectedCategories, categoryId];
    setSelectedCategories(updated);
    router.push(buildFilterUrl({ cats: updated }));
  };

  const handleTogglePublisher = (publisherId: string) => {
    const updated = selectedPublishers.includes(publisherId)
      ? selectedPublishers.filter((id) => id !== publisherId)
      : [...selectedPublishers, publisherId];
    setSelectedPublishers(updated);
    router.push(buildFilterUrl({ pubs: updated }));
  };

  const handleToggleAuthor = (authorId: string) => {
    const updated = selectedAuthors.includes(authorId)
      ? selectedAuthors.filter((id) => id !== authorId)
      : [...selectedAuthors, authorId];
    setSelectedAuthors(updated);
    router.push(buildFilterUrl({ auths: updated }));
  };

  const handlePriceRangeChange = (range: number[]) => {
    setPriceRange(range);
    setCurrentPage(1);
    router.push(buildFilterUrl({ range, page: 1 }));
  };

  const handleSortChange = (sort: string) => {
    setSortBy(sort);
    setCurrentPage(1);
    router.push(buildFilterUrl({ sort, page: 1 }));
  };

  const handleClearSearch = () => {
    router.push(buildFilterUrl({ search: "" }));
  };

  const handlePageChange = (page: number) => {
    setCurrentPage(page);
    router.push(buildFilterUrl({ page }));
  };

  const handleClearAllFilters = () => {
    setSelectedCategories([]);
    setSelectedPublishers([]);
    setPriceRange([PRICE_RANGE.min, PRICE_RANGE.max]);
    setSelectedAuthors([]);
    setSortBy("name");
    setCurrentPage(1);
    router.push(`/shop?page=1`);
  };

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
          setPriceRange={handlePriceRangeChange}
          categories={categories}
          selectedCategories={selectedCategories}
          onToggleCategory={handleToggleCategory}
          publishers={publishers}
          selectedPublishers={selectedPublishers}
          onTogglePublisher={handleTogglePublisher}
          authors={authors}
          selectedAuthors={selectedAuthors}
          onToggleAuthor={handleToggleAuthor}
          isFilterOpen={isFilterOpen}
          setIsFilterOpen={setIsFilterOpen}
        />

        <section className="grow">
          <ShopToolbar
            searchQuery={searchQuery}
            categoryName={selectedCategoryName}
            onClearSearch={handleClearSearch}
            totalCount={totalCount}
            itemsPerPage={SHOP_ITEMS_PER_PAGE}
            currentPage={currentPage}
            sortBy={sortBy}
            onSortChange={handleSortChange}
            onOpenFilters={() => setIsFilterOpen(true)}
          />

          <BookGrid
            books={books}
            isLoading={isLoading}
            totalPages={totalPages}
            currentPage={currentPage}
            onPageChange={handlePageChange}
            onClearFilters={handleClearAllFilters}
            getPageHref={(page) => buildFilterUrl({ page })}
          />
        </section>
      </div>
    </div>
  );
}
