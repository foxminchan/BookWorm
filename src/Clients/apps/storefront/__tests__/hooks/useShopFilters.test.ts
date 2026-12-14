import { act, renderHook } from "@testing-library/react";
import { withNuqsTestingAdapter } from "nuqs/adapters/testing";
import { describe, expect, it } from "vitest";

import { useShopFilters } from "@/hooks/useShopFilters";

function renderShopFilters(searchParams?: string | URLSearchParams) {
  return renderHook(() => useShopFilters(), {
    wrapper: withNuqsTestingAdapter({
      searchParams,
      hasMemory: true,
    }),
  });
}

describe("useShopFilters", () => {
  it("should initialize with default values when no URL params", () => {
    const { result } = renderShopFilters();

    expect(result.current.currentPage).toBe(1);
    expect(result.current.priceRange).toEqual([0, 100]);
    expect(result.current.selectedAuthors).toEqual([]);
    expect(result.current.selectedPublishers).toEqual([]);
    expect(result.current.selectedCategories).toEqual([]);
    expect(result.current.searchQuery).toBe("");
    expect(result.current.sortBy).toBe("name");
    expect(result.current.isFilterOpen).toBe(false);
  });

  it("should parse category, publisher, author, search, and page from URL params", () => {
    const { result } = renderShopFilters(
      "?category=science&publisher=oreilly&author=martin-fowler&search=refactoring&page=2",
    );

    expect(result.current.selectedCategories).toEqual(["science"]);
    expect(result.current.selectedPublishers).toEqual(["oreilly"]);
    expect(result.current.selectedAuthors).toEqual(["martin-fowler"]);
    expect(result.current.searchQuery).toBe("refactoring");
    expect(result.current.currentPage).toBe(2);
  });

  it("should parse multiple comma-separated categories", () => {
    const { result } = renderShopFilters("?category=fiction,design");

    expect(result.current.selectedCategories).toEqual(["fiction", "design"]);
  });

  it("should clamp invalid or non-positive page numbers to 1", () => {
    const { result: invalidResult } = renderShopFilters("?page=invalid");
    expect(invalidResult.current.currentPage).toBe(1);

    const { result: zeroResult } = renderShopFilters("?page=0");
    expect(zeroResult.current.currentPage).toBe(1);
  });

  it("should parse sort and price range from URL params", () => {
    const { result } = renderShopFilters(
      "?sort=price-low&minPrice=15&maxPrice=75",
    );

    expect(result.current.sortBy).toBe("price-low");
    expect(result.current.priceRange).toEqual([15, 75]);
  });

  it("should clamp and normalize inverted price range params", () => {
    const { result } = renderShopFilters("?minPrice=80&maxPrice=20");

    expect(result.current.priceRange).toEqual([20, 80]);
  });

  it("should update URL state via setters and reset page to 1", () => {
    const { result } = renderShopFilters("?page=3");

    act(() => {
      result.current.setSelectedCategories(["cat-1"]);
    });

    expect(result.current.selectedCategories).toEqual(["cat-1"]);
    expect(result.current.currentPage).toBe(1);

    act(() => {
      result.current.setSearchQuery("dune");
    });

    expect(result.current.searchQuery).toBe("dune");

    act(() => {
      result.current.setCurrentPage(2);
    });

    expect(result.current.currentPage).toBe(2);
    expect(result.current.buildFilterUrl({ page: 4 })).toBe(
      "/shop?category=cat-1&search=dune&page=4",
    );
  });

  it("should reset all filters when resetFilters is called", () => {
    const { result } = renderShopFilters(
      "?category=fiction&search=test&sort=price-low&minPrice=10&maxPrice=50&page=3",
    );

    act(() => {
      result.current.resetFilters();
    });

    expect(result.current.selectedCategories).toEqual([]);
    expect(result.current.searchQuery).toBe("");
    expect(result.current.sortBy).toBe("name");
    expect(result.current.priceRange).toEqual([0, 100]);
    expect(result.current.currentPage).toBe(1);
  });
});
