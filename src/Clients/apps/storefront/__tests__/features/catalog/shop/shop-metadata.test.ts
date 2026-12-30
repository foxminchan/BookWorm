import { beforeEach, describe, expect, it, vi } from "vitest";

import { SHOP_ITEMS_PER_PAGE } from "@/config/app-config";
import {
  buildPaginationUrls,
  checkHasNextPage,
  resolveShopMetadataText,
} from "@/features/catalog/shop/shop-metadata";

const mockGetCachedBooks = vi.hoisted(() => vi.fn());
const mockGetCachedCategories = vi.hoisted(() => vi.fn());

vi.mock("@/lib/cached-catalog", () => ({
  getCachedBooks: mockGetCachedBooks,
  getCachedCategories: mockGetCachedCategories,
}));

describe("shop-metadata", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  describe("resolveShopMetadataText", () => {
    it("returns default metadata for page 1", async () => {
      const result = await resolveShopMetadataText({}, 1);

      expect(result.title).toBe("Shop Books");
      expect(result.description).toContain("curated collection");
      expect(result.keywords).toEqual([
        "books",
        "online bookstore",
        "buy books",
        "literature",
      ]);
    });

    it("returns search metadata and appends page number when > 1", async () => {
      const result = await resolveShopMetadataText({ search: "dune" }, 2);

      expect(result.title).toBe('Search: "dune" - Page 2');
      expect(result.description).toContain('Search results for "dune"');
      expect(result.keywords).toContain("dune");
    });

    it("returns category metadata when matching category is found", async () => {
      mockGetCachedCategories.mockResolvedValue([
        { id: "cat-1", name: "Sci-Fi" },
      ]);

      const result = await resolveShopMetadataText({ category: "cat-1" }, 1);

      expect(result.title).toBe("Sci-Fi Books");
      expect(result.description).toContain("Sci-Fi books");
      expect(result.keywords).toContain("Sci-Fi");
    });

    it("falls back to Unknown Category keyword when category name is missing", async () => {
      mockGetCachedCategories.mockResolvedValue([
        { id: "cat-1", name: undefined },
      ]);

      const result = await resolveShopMetadataText({ category: "cat-1" }, 1);

      expect(result.keywords).toContain("Unknown Category");
    });

    it("keeps default metadata when category is not found", async () => {
      mockGetCachedCategories.mockResolvedValue([
        { id: "cat-other", name: "Fantasy" },
      ]);

      const result = await resolveShopMetadataText({ category: "missing" }, 3);

      expect(result.title).toBe("Shop Books - Page 3");
    });
  });

  describe("checkHasNextPage", () => {
    const sortParams = { orderBy: "name", isDescending: false };

    it("returns true when totalCount exceeds current page items", async () => {
      mockGetCachedBooks.mockResolvedValue({
        totalCount: SHOP_ITEMS_PER_PAGE + 1,
      });

      const hasNext = await checkHasNextPage(
        { category: "cat-1", publisher: "pub-1", author: "auth-1" },
        1,
        0,
        100,
        sortParams,
      );
      expect(hasNext).toBe(true);
      expect(mockGetCachedBooks).toHaveBeenCalledWith(
        expect.objectContaining({
          categoryId: ["cat-1"],
          publisherId: ["pub-1"],
          authorIds: ["auth-1"],
        }),
      );
    });

    it("returns false when totalCount does not exceed current page items", async () => {
      mockGetCachedBooks.mockResolvedValue({
        totalCount: SHOP_ITEMS_PER_PAGE,
      });

      const hasNext = await checkHasNextPage({}, 1, 0, 100, sortParams);
      expect(hasNext).toBe(false);
    });

    it("returns false when getCachedBooks returns null/undefined", async () => {
      mockGetCachedBooks.mockResolvedValue(undefined);

      const hasNext = await checkHasNextPage({}, 1, 0, 100, sortParams);
      expect(hasNext).toBe(false);
    });

    it("returns false when getCachedBooks throws", async () => {
      mockGetCachedBooks.mockRejectedValue(new Error("Network error"));

      const hasNext = await checkHasNextPage({}, 1, 0, 100, sortParams);
      expect(hasNext).toBe(false);
    });
  });

  describe("buildPaginationUrls", () => {
    it("returns only nextUrl on page 1 when hasNextPage is true", () => {
      const result = buildPaginationUrls(
        "https://example.com/shop",
        "sort=name",
        1,
        true,
      );

      expect(result.prevUrl).toBeUndefined();
      expect(result.nextUrl).toBe("https://example.com/shop?sort=name&page=2");
    });

    it("returns undefined prevUrl and nextUrl on page 1 with no next page", () => {
      const result = buildPaginationUrls(
        "https://example.com/shop",
        "",
        1,
        false,
      );

      expect(result.prevUrl).toBeUndefined();
      expect(result.nextUrl).toBeUndefined();
    });

    it("omits query string on prevUrl when going from page 2 to page 1 with no other params", () => {
      const result = buildPaginationUrls(
        "https://example.com/shop",
        "page=2",
        2,
        true,
      );

      expect(result.prevUrl).toBe("https://example.com/shop");
      expect(result.nextUrl).toBe("https://example.com/shop?page=3");
    });

    it("preserves other params while deleting page param when going from page 2 to page 1", () => {
      const result = buildPaginationUrls(
        "https://example.com/shop",
        "category=1&page=2",
        2,
        false,
      );

      expect(result.prevUrl).toBe("https://example.com/shop?category=1");
      expect(result.nextUrl).toBeUndefined();
    });

    it("sets page=currentPage-1 on prevUrl when currentPage > 2", () => {
      const result = buildPaginationUrls(
        "https://example.com/shop",
        "page=3&sort=price",
        3,
        true,
      );

      expect(result.prevUrl).toBe("https://example.com/shop?page=2&sort=price");
      expect(result.nextUrl).toBe("https://example.com/shop?page=4&sort=price");
    });
  });
});
