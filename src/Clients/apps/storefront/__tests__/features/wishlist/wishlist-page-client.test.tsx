import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

import WishlistPageClient from "@/features/wishlist/wishlist-page-client";

import { renderWithProviders } from "../../utils/test-utils";

const mockUseSession = vi.hoisted(() => vi.fn());
const mockUseWishlist = vi.hoisted(() => vi.fn());
const mockUseBasket = vi.hoisted(() => vi.fn());
const mockUseCreateBasket = vi.hoisted(() => vi.fn());
const mockUseUpdateBasket = vi.hoisted(() => vi.fn());
const mockUseRemoveFromWishlist = vi.hoisted(() => vi.fn());

vi.mock("@/lib/auth-client", () => ({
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
});
