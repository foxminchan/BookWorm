import * as nextNavigation from "next/navigation";

import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import ProductActions from "@/features/catalog/product/product-actions";

import { renderWithProviders } from "../../../utils/test-utils";

const mockPush = vi.hoisted(() => vi.fn());
const mockUseSession = vi.hoisted(() =>
  vi.fn<() => { data: { user: { id: string; name: string } } | null }>(() => ({
    data: { user: { id: "1", name: "Test User" } },
  })),
);

// Mock auth-client
vi.mock("@workspace/storefront-shell/auth-client", () => ({
  useSession: mockUseSession,
}));

describe("ProductActions", () => {
  const mockOnAddToBasket = vi.fn();
  const mockOnQuantityChange = vi.fn();
  const mockOnDecrease = vi.fn();
  const mockOnIncrease = vi.fn();

  const defaultProps = {
    quantity: 0,
    status: "InStock",
    isAddingToBasket: false,
    onAddToBasket: mockOnAddToBasket,
    onQuantityChange: mockOnQuantityChange,
    onDecrease: mockOnDecrease,
    onIncrease: mockOnIncrease,
  };

  let useRouterSpy: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    vi.clearAllMocks();
    useRouterSpy = vi.spyOn(nextNavigation, "useRouter").mockReturnValue({
      push: mockPush,
    } as unknown as ReturnType<typeof nextNavigation.useRouter>);
  });

  afterEach(() => {
    useRouterSpy.mockRestore();
  });

  it("should display add to basket button when quantity is 0", () => {
    renderWithProviders(<ProductActions {...defaultProps} />);

    expect(
      screen.getByRole("button", { name: /add to basket/i }),
    ).toBeInTheDocument();
  });

  it("should call onAddToBasket when clicked", async () => {
    const user = userEvent.setup();
    renderWithProviders(<ProductActions {...defaultProps} />);

    const addButton = screen.getByRole("button", { name: /add to basket/i });
    await user.click(addButton);

    expect(mockOnAddToBasket).toHaveBeenCalledTimes(1);
  });

  it("should disable button when out of stock", () => {
    renderWithProviders(
      <ProductActions {...defaultProps} status="OutOfStock" />,
    );

    const addButton = screen.getByRole("button", { name: /add to basket/i });
    expect(addButton).toBeDisabled();
  });

  it("should show loading state", () => {
    renderWithProviders(
      <ProductActions {...defaultProps} isAddingToBasket={true} />,
    );

    expect(screen.getByText("Adding...")).toBeInTheDocument();
  });

  it("should disable during loading", () => {
    renderWithProviders(
      <ProductActions {...defaultProps} isAddingToBasket={true} />,
    );

    const addButton = screen.getByRole("button", { name: /adding/i });
    expect(addButton).toBeDisabled();
  });

  it("should display quantity control when quantity > 0", () => {
    renderWithProviders(<ProductActions {...defaultProps} quantity={5} />);

    expect(
      screen.queryByRole("button", { name: /add to basket/i }),
    ).not.toBeInTheDocument();
    expect(screen.getByRole("textbox")).toBeInTheDocument();
  });

  it("should have shopping basket icon", () => {
    const { container } = renderWithProviders(
      <ProductActions {...defaultProps} />,
    );

    const icon = container.querySelector("svg");
    expect(icon).toBeInTheDocument();
  });

  it("should have loader icon when adding", () => {
    const { container } = renderWithProviders(
      <ProductActions {...defaultProps} isAddingToBasket={true} />,
    );

    const loader = container.querySelector(".animate-spin");
    expect(loader).toBeInTheDocument();
  });

  it("should pass quantity to control component", () => {
    renderWithProviders(<ProductActions {...defaultProps} quantity={3} />);

    const input = screen.getByRole("textbox");
    expect(input).toHaveValue("3");
  });

  it("should have correct button styling", () => {
    renderWithProviders(<ProductActions {...defaultProps} />);

    const button = screen.getByRole("button", { name: /add to basket/i });
    expect(button).toHaveClass("rounded-full");
  });

  it("should display out of stock correctly", () => {
    renderWithProviders(
      <ProductActions {...defaultProps} status="OutOfStock" />,
    );

    const button = screen.getByRole("button", { name: /add to basket/i });
    expect(button).toBeDisabled();
    expect(screen.getByText(/add to basket/i)).toBeInTheDocument();
  });

  it("should show login dialog when unauthenticated user clicks add to basket, and handle cancel and login", async () => {
    mockUseSession.mockReturnValueOnce({ data: null });
    mockUseSession.mockReturnValueOnce({ data: null });
    mockUseSession.mockReturnValue({ data: null });
    const user = userEvent.setup();

    renderWithProviders(<ProductActions {...defaultProps} />);

    await user.click(screen.getByRole("button", { name: /add to basket/i }));
    expect(screen.getByText("Login Required")).toBeInTheDocument();
    expect(mockOnAddToBasket).not.toHaveBeenCalled();

    // Click Cancel to close dialog
    await user.click(screen.getByRole("button", { name: /cancel/i }));
    expect(screen.queryByText("Login Required")).not.toBeInTheDocument();

    // Open again and click Login
    await user.click(screen.getByRole("button", { name: /add to basket/i }));
    await user.click(screen.getByRole("button", { name: /^login$/i }));
    expect(mockPush).toHaveBeenCalledWith("/login");
  });

  it("should toggle wishlist button with accessible state when provided", async () => {
    mockUseSession.mockReturnValue({
      data: { user: { id: "1", name: "Test User" } },
    });
    const onToggleWishlist = vi.fn();
    const user = userEvent.setup();

    renderWithProviders(
      <ProductActions
        {...defaultProps}
        isInWishlist={false}
        onToggleWishlist={onToggleWishlist}
      />,
    );

    const button = screen.getByRole("button", { name: /save to wishlist/i });
    expect(button).toHaveAttribute("aria-pressed", "false");

    await user.click(button);
    expect(onToggleWishlist).toHaveBeenCalledTimes(1);
  });

  it("should show saved state and prompt unauthenticated user on wishlist toggle", async () => {
    const onToggleWishlist = vi.fn();
    const user = userEvent.setup();

    mockUseSession.mockReturnValue({
      data: { user: { id: "1", name: "Test User" } },
    });
    const { unmount } = renderWithProviders(
      <ProductActions
        {...defaultProps}
        isInWishlist={true}
        onToggleWishlist={onToggleWishlist}
      />,
    );

    const savedButton = screen.getByRole("button", {
      name: /remove from wishlist/i,
    });
    expect(savedButton).toHaveAttribute("aria-pressed", "true");
    expect(savedButton).toHaveTextContent("Saved");
    unmount();

    mockUseSession.mockReturnValue({ data: null });
    renderWithProviders(
      <ProductActions
        {...defaultProps}
        isInWishlist={false}
        onToggleWishlist={onToggleWishlist}
      />,
    );

    await user.click(screen.getByRole("button", { name: /save to wishlist/i }));
    expect(screen.getByText("Login Required")).toBeInTheDocument();
    expect(onToggleWishlist).not.toHaveBeenCalled();
  });

  it("should toggle stock alert button when out of stock and authenticated", async () => {
    mockUseSession.mockReturnValue({
      data: { user: { id: "1", name: "Test User" } },
    });
    const onToggleStockAlert = vi.fn();
    const user = userEvent.setup();

    renderWithProviders(
      <ProductActions
        {...defaultProps}
        status="OutOfStock"
        isStockAlertSubscribed={false}
        onToggleStockAlert={onToggleStockAlert}
      />,
    );

    const button = screen.getByRole("button", {
      name: /notify me when back in stock/i,
    });
    expect(button).toHaveAttribute("aria-pressed", "false");
    expect(button).toHaveTextContent("Notify Me");

    await user.click(button);
    expect(onToggleStockAlert).toHaveBeenCalledTimes(1);
  });

  it("should show alert set state and prompt unauthenticated user on stock alert toggle", async () => {
    const onToggleStockAlert = vi.fn();
    const user = userEvent.setup();

    mockUseSession.mockReturnValue({
      data: { user: { id: "1", name: "Test User" } },
    });
    const { unmount } = renderWithProviders(
      <ProductActions
        {...defaultProps}
        status="OutOfStock"
        isStockAlertSubscribed={true}
        onToggleStockAlert={onToggleStockAlert}
      />,
    );

    const alertSetButton = screen.getByRole("button", {
      name: /remove back-in-stock alert/i,
    });
    expect(alertSetButton).toHaveAttribute("aria-pressed", "true");
    expect(alertSetButton).toHaveTextContent("Alert Set");
    unmount();

    mockUseSession.mockReturnValue({ data: null });
    renderWithProviders(
      <ProductActions
        {...defaultProps}
        status="OutOfStock"
        isStockAlertSubscribed={false}
        onToggleStockAlert={onToggleStockAlert}
      />,
    );

    await user.click(
      screen.getByRole("button", { name: /notify me when back in stock/i }),
    );
    expect(screen.getByText("Login Required")).toBeInTheDocument();
    expect(onToggleStockAlert).not.toHaveBeenCalled();
  });
});
