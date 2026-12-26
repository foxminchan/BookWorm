import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { renderWithProviders, screen } from "@/__tests__/utils/test-utils";
import ShopPageClient from "@/features/catalog/shop/shop-page-client";

const mockUseShopFilters = vi.hoisted(() => vi.fn());
const mockUseShopData = vi.hoisted(() => vi.fn());

vi.mock("@/features/catalog/shop/useShopFilters", () => ({
  useShopFilters: mockUseShopFilters,
}));

vi.mock("@/features/catalog/shop/useShopData", () => ({
  useShopData: mockUseShopData,
}));

vi.mock("@/features/catalog/shop/book-grid", () => ({
  default: ({
    books,
    isLoading,
    totalPages,
    currentPage,
    onPageChange,
    onClearFilters,
    getPageHref,
  }: Record<string, unknown>) => (
    <div
      data-testid="book-grid"
      data-count={Array.isArray(books) ? books.length : 0}
      data-loading={String(isLoading)}
      data-pages={totalPages}
      data-page={currentPage}
      data-page-href={(getPageHref as (page: number) => string)(2)}
    >
      <button
        type="button"
        data-testid="change-page"
        onClick={() => (onPageChange as (page: number) => void)(2)}
      >
        Page 2
      </button>
      <button
        type="button"
        data-testid="clear-filters"
        onClick={onClearFilters as () => void}
      >
        Clear
      </button>
    </div>
  ),
}));

vi.mock("@/features/catalog/shop/shop-filters", () => ({
  default: ({
    onToggleCategory,
    onTogglePublisher,
    onToggleAuthor,
    setPriceRange,
  }: Record<string, unknown>) => (
    <div data-testid="shop-filters">
      <button
        type="button"
        data-testid="toggle-category"
        onClick={() => (onToggleCategory as (id: string) => void)("cat-1")}
      >
        Toggle Cat
      </button>
      <button
        type="button"
        data-testid="toggle-publisher"
        onClick={() => (onTogglePublisher as (id: string) => void)("pub-1")}
      >
        Toggle Pub
      </button>
      <button
        type="button"
        data-testid="toggle-author"
        onClick={() => (onToggleAuthor as (id: string) => void)("auth-1")}
      >
        Toggle Author
      </button>
      <button
        type="button"
        data-testid="change-price-range"
        onClick={() => (setPriceRange as (range: number[]) => void)([10, 50])}
      >
        Change Price
      </button>
    </div>
  ),
}));

vi.mock("@/features/catalog/shop/shop-toolbar", () => ({
  default: ({
    categoryName,
    onClearSearch,
    onOpenFilters,
    onSortChange,
  }: Record<string, unknown>) => (
    <div
      data-testid="shop-toolbar"
      data-category-name={String(categoryName ?? "")}
    >
      <button
        type="button"
        data-testid="clear-search"
        onClick={onClearSearch as () => void}
      >
        Clear Search
      </button>
      <button
        type="button"
        data-testid="open-filters"
        onClick={onOpenFilters as () => void}
      >
        Open Filters
      </button>
      <button
        type="button"
        data-testid="sort-change"
        onClick={() => (onSortChange as (sort: string) => void)("price-low")}
      >
        Sort
      </button>
    </div>
  ),
}));

const defaultFilterState = {
  currentPage: 1,
  setCurrentPage: vi.fn(),
  priceRange: [0, 100],
  setPriceRange: vi.fn(),
  selectedAuthors: [] as string[],
  setSelectedAuthors: vi.fn(),
  selectedPublishers: [] as string[],
  setSelectedPublishers: vi.fn(),
  selectedCategories: [] as string[],
  setSelectedCategories: vi.fn(),
  searchQuery: "",
  setSearchQuery: vi.fn(),
  sortBy: "name",
  setSortBy: vi.fn(),
  resetFilters: vi.fn(),
  buildFilterUrl: vi.fn(
    ({ page = 1 }: { page?: number }) => `/shop?page=${page}`,
  ),
  isFilterOpen: false,
  setIsFilterOpen: vi.fn(),
};

const defaultShopData = {
  booksData: {
    items: [
      { id: "1", name: "Book 1", price: 10 },
      { id: "2", name: "Book 2", price: 20 },
    ],
    totalCount: 2,
  },
  categories: [],
  publishers: [],
  authors: [],
  isLoading: false,
};

function setupMocks(
  filterOverrides: Partial<typeof defaultFilterState> = {},
  dataOverrides: Partial<typeof defaultShopData> = {},
) {
  mockUseShopFilters.mockReturnValue({
    ...defaultFilterState,
    ...filterOverrides,
  });
  mockUseShopData.mockReturnValue({
    ...defaultShopData,
    ...dataOverrides,
  });
}

describe("ShopPageClient", () => {
  const user = userEvent.setup();

  beforeEach(() => {
    vi.clearAllMocks();
    setupMocks();
  });

  it("renders shop page with child components", () => {
    renderWithProviders(<ShopPageClient />);

    expect(screen.getByTestId("shop-filters")).toBeInTheDocument();
    expect(screen.getByTestId("shop-toolbar")).toBeInTheDocument();
    expect(screen.getByTestId("book-grid")).toBeInTheDocument();
  });

  it("passes correct book count and total pages to grid", () => {
    setupMocks({}, { booksData: { items: [], totalCount: 20 } });
    renderWithProviders(<ShopPageClient />);

    const grid = screen.getByTestId("book-grid");
    expect(grid).toHaveAttribute("data-count", "0");
    expect(grid).toHaveAttribute("data-pages", "3");
  });

  it("toggles category, publisher, and author filters", async () => {
    renderWithProviders(<ShopPageClient />);

    await user.click(screen.getByTestId("toggle-category"));
    expect(defaultFilterState.setSelectedCategories).toHaveBeenCalledWith([
      "cat-1",
    ]);

    await user.click(screen.getByTestId("toggle-publisher"));
    expect(defaultFilterState.setSelectedPublishers).toHaveBeenCalledWith([
      "pub-1",
    ]);

    await user.click(screen.getByTestId("toggle-author"));
    expect(defaultFilterState.setSelectedAuthors).toHaveBeenCalledWith([
      "auth-1",
    ]);
  });

  it("removes category when already selected", async () => {
    setupMocks({ selectedCategories: ["cat-1"] });
    renderWithProviders(<ShopPageClient />);

    await user.click(screen.getByTestId("toggle-category"));
    expect(defaultFilterState.setSelectedCategories).toHaveBeenCalledWith([]);
  });

  it("clears search, changes page, and resets filters", async () => {
    renderWithProviders(<ShopPageClient />);

    await user.click(screen.getByTestId("clear-search"));
    expect(defaultFilterState.setSearchQuery).toHaveBeenCalledWith("");

    await user.click(screen.getByTestId("change-page"));
    expect(defaultFilterState.setCurrentPage).toHaveBeenCalledWith(2);

    await user.click(screen.getByTestId("clear-filters"));
    expect(defaultFilterState.resetFilters).toHaveBeenCalled();
  });

  it("updates sort, price range, and filter sheet state", async () => {
    renderWithProviders(<ShopPageClient />);

    await user.click(screen.getByTestId("open-filters"));
    expect(defaultFilterState.setIsFilterOpen).toHaveBeenCalledWith(true);

    await user.click(screen.getByTestId("sort-change"));
    expect(defaultFilterState.setSortBy).toHaveBeenCalledWith("price-low");

    await user.click(screen.getByTestId("change-price-range"));
    expect(defaultFilterState.setPriceRange).toHaveBeenCalledWith([10, 50]);
  });

  it("passes selected category name to toolbar and builds page href", () => {
    setupMocks(
      {
        selectedCategories: ["cat-1"],
        buildFilterUrl: vi.fn(
          ({ page = 1 }: { page?: number }) =>
            `/shop?category=cat-1&page=${page}`,
        ),
      },
      {
        categories: [{ id: "cat-1", name: "Fiction" } as never],
      },
    );
    renderWithProviders(<ShopPageClient />);

    expect(screen.getByTestId("shop-toolbar")).toHaveAttribute(
      "data-category-name",
      "Fiction",
    );
    expect(screen.getByTestId("book-grid")).toHaveAttribute(
      "data-page-href",
      "/shop?category=cat-1&page=2",
    );
  });

  it("handles missing booksData items and totalCount", () => {
    setupMocks({}, { booksData: undefined as never });
    renderWithProviders(<ShopPageClient />);

    const grid = screen.getByTestId("book-grid");
    expect(grid).toHaveAttribute("data-count", "0");
    expect(grid).toHaveAttribute("data-pages", "0");
  });
});
