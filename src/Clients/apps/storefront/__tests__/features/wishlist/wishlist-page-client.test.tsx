import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { toast } from "@workspace/ui/components/sonner";

import WishlistPageClient from "@/features/wishlist/wishlist-page-client";

import { renderWithProviders } from "../../utils/test-utils";

const mockUseSession = vi.hoisted(() => vi.fn());
const mockUseWishlist = vi.hoisted(() => vi.fn());
const mockUseBasket = vi.hoisted(() => vi.fn());
const mockUseCreateBasket = vi.hoisted(() => vi.fn());
const mockUseUpdateBasket = vi.hoisted(() => vi.fn());
const mockUseRemoveFromWishlist = vi.hoisted(() => vi.fn());

vi.mock("@workspace/storefront-shell/auth-client", () => ({
  useSession: mockUseSession,
}));
vi.mock("@workspace/api-hooks/basket/useWishlist", () => ({
  default: mockUseWishlist,
}));
vi.mock("@workspace/api-hooks/basket/useBasket", () => ({
  default: mockUseBasket,
}));
vi.mock("@workspace/api-hooks/basket/useCreateBasket", () => ({
  default: mockUseCreateBasket,
}));
vi.mock("@workspace/api-hooks/basket/useUpdateBasket", () => ({
  default: mockUseUpdateBasket,
}));
vi.mock("@workspace/api-hooks/basket/useRemoveFromWishlist", () => ({
  default: mockUseRemoveFromWishlist,
}));

describe("WishlistPageClient", () => {
  const mockRemove = vi.fn();
  const mockCreateBasket = vi.fn();
  const mockUpdateBasket = vi.fn();

  beforeEach(() => {
    vi.clearAllMocks();
    mockUseSession.mockReturnValue({
      data: { user: { id: "user-1", name: "Test User" } },
      isPending: false,
    });
    mockUseWishlist.mockReturnValue({
      data: { items: [] },
      isLoading: false,
      isError: false,
    });
    mockUseBasket.mockReturnValue({
      data: { items: [] },
      refetch: vi.fn(),
    });
    mockUseCreateBasket.mockReturnValue({
      mutate: mockCreateBasket,
      isPending: false,
    });
    mockUseUpdateBasket.mockReturnValue({
      mutate: mockUpdateBasket,
      isPending: false,
    });
    mockUseRemoveFromWishlist.mockReturnValue({
      mutate: mockRemove,
      isPending: false,
    });
  });

  it("shows sign-in prompt for unauthenticated users", () => {
    mockUseSession.mockReturnValue({ data: null, isPending: false });

    renderWithProviders(<WishlistPageClient />);

    expect(
      screen.getByText("Sign in to view your wishlist"),
    ).toBeInTheDocument();
  });

  it("shows empty state when wishlist has no items", () => {
    renderWithProviders(<WishlistPageClient />);

    expect(screen.getByText("Your wishlist is empty")).toBeInTheDocument();
  });

  it("renders saved items and handles remove and add to basket", async () => {
    const user = userEvent.setup();
    mockUseWishlist.mockReturnValue({
      data: {
        items: [
          {
            id: "book-1",
            addedAt: "2026-01-01T00:00:00Z",
            name: "Clean Architecture",
            price: 40,
            priceSale: 30,
          },
        ],
      },
      isLoading: false,
      isError: false,
    });

    renderWithProviders(<WishlistPageClient />);

    const link = screen.getByRole("link", { name: "Clean Architecture" });
    expect(link).toHaveAttribute("href", "/shop/book-1");

    await user.click(
      screen.getByRole("button", { name: /add clean architecture to basket/i }),
    );
    expect(mockCreateBasket).toHaveBeenCalledWith({
      items: [{ id: "book-1", quantity: 1 }],
    });

    await user.click(
      screen.getByRole("button", {
        name: /remove clean architecture from wishlist/i,
      }),
    );
    expect(mockRemove).toHaveBeenCalledWith("book-1");
  });

  it("shows loading and error states", () => {
    mockUseWishlist.mockReturnValue({
      data: undefined,
      isLoading: true,
      isError: false,
    });
    const { unmount } = renderWithProviders(<WishlistPageClient />);
    expect(screen.getByLabelText("Loading wishlist")).toBeInTheDocument();
    unmount();

    mockUseWishlist.mockReturnValue({
      data: undefined,
      isLoading: false,
      isError: true,
    });
    renderWithProviders(<WishlistPageClient />);
    expect(
      screen.getByText("Unable to load your wishlist"),
    ).toBeInTheDocument();
  });

  it("handles regular price, plural count, updating existing basket, and toast callbacks", async () => {
    const successSpy = vi.spyOn(toast, "success").mockImplementation(() => "");
    const errorSpy = vi.spyOn(toast, "error").mockImplementation(() => "");
    const refetchBasket = vi.fn();
    const user = userEvent.setup();

    mockUseBasket.mockReturnValue({
      data: {
        items: [
          { id: "book-1", quantity: 1 },
          { id: "other-book", quantity: 2 },
        ],
      },
      refetch: refetchBasket,
    });
    mockUseWishlist.mockReturnValue({
      data: {
        items: [
          {
            id: "book-1",
            addedAt: "2026-01-01T00:00:00Z",
            name: null,
            price: 25,
            priceSale: null,
          },
          {
            id: "book-2",
            addedAt: "2026-01-02T00:00:00Z",
            name: "Refactoring",
            price: 50,
            priceSale: null,
          },
        ],
      },
      isLoading: false,
      isError: false,
    });

    renderWithProviders(<WishlistPageClient />);

    expect(screen.getByText("2 books saved")).toBeInTheDocument();
    expect(
      screen.getByRole("link", { name: "Untitled book" }),
    ).toBeInTheDocument();

    // Existing item in basket -> increments quantity
    await user.click(
      screen.getByRole("button", { name: /add untitled book to basket/i }),
    );
    expect(mockUpdateBasket).toHaveBeenCalledWith({
      request: {
        items: [
          { id: "book-1", quantity: 2 },
          { id: "other-book", quantity: 2 },
        ],
      },
    });

    // Absent item in existing basket -> appends quantity 1
    await user.click(
      screen.getByRole("button", { name: /add refactoring to basket/i }),
    );
    expect(mockUpdateBasket).toHaveBeenCalledWith({
      request: {
        items: [
          { id: "book-1", quantity: 1 },
          { id: "other-book", quantity: 2 },
          { id: "book-2", quantity: 1 },
        ],
      },
    });

    // Invoke mutation callbacks to cover toast & refetch paths
    const removeOpts = mockUseRemoveFromWishlist.mock.calls[0]?.[0];
    removeOpts.onSuccess();
    removeOpts.onError();
    const createOpts = mockUseCreateBasket.mock.calls[0]?.[0];
    createOpts.onSuccess();
    createOpts.onError();
    const updateOpts = mockUseUpdateBasket.mock.calls[0]?.[0];
    updateOpts.onSuccess();
    updateOpts.onError();

    expect(refetchBasket).toHaveBeenCalledTimes(2);
    expect(successSpy).toHaveBeenCalledWith("Removed from wishlist");
    expect(errorSpy).toHaveBeenCalledWith("Failed to remove from wishlist");
    expect(successSpy).toHaveBeenCalledWith("Added to basket");
    expect(errorSpy).toHaveBeenCalledWith("Failed to add to basket");

    successSpy.mockRestore();
    errorSpy.mockRestore();
  });

  it("falls back cleanly when wishlist, basket, or item price are missing", async () => {
    const user = userEvent.setup();

    mockUseWishlist.mockReturnValue({
      data: undefined,
      isLoading: false,
      isError: false,
    });
    const { unmount } = renderWithProviders(<WishlistPageClient />);
    expect(screen.getByText("Your wishlist is empty")).toBeInTheDocument();
    unmount();

    mockUseBasket.mockReturnValue({
      data: undefined,
      refetch: vi.fn(),
    });
    mockUseWishlist.mockReturnValue({
      data: {
        items: [
          {
            id: "book-missing-price",
            addedAt: "2026-01-01T00:00:00Z",
            name: "No Price Book",
            price: null,
            priceSale: null,
          },
        ],
      },
      isLoading: false,
      isError: false,
    });

    renderWithProviders(<WishlistPageClient />);
    await user.click(
      screen.getByRole("button", { name: /add no price book to basket/i }),
    );
    expect(mockCreateBasket).toHaveBeenCalledWith({
      items: [{ id: "book-missing-price", quantity: 1 }],
    });
  });
});
