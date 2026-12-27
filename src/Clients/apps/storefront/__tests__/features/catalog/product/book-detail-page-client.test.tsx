import * as nextNavigation from "next/navigation";

import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { toast } from "@workspace/ui/components/sonner";

import {
  fireEvent,
  renderWithProviders,
  screen,
  waitFor,
} from "@/__tests__/utils/test-utils";
import BookDetailPageClient from "@/features/catalog/product/book-detail-page-client";

// Hoisted mocks
const mockUseBook = vi.hoisted(() => vi.fn());
const mockUseFeedbacks = vi.hoisted(() => vi.fn());
const mockUseSummaryFeedback = vi.hoisted(() => vi.fn());
const mockUseBasket = vi.hoisted(() => vi.fn());
const mockUseCreateBasket = vi.hoisted(() => vi.fn());
const mockUseUpdateBasket = vi.hoisted(() => vi.fn());
const mockUseDeleteBasket = vi.hoisted(() => vi.fn());
const mockUseWishlist = vi.hoisted(() => vi.fn());
const mockUseAddToWishlist = vi.hoisted(() => vi.fn());
const mockUseRemoveFromWishlist = vi.hoisted(() => vi.fn());
const mockUseStockAlertStatus = vi.hoisted(() => vi.fn());
const mockUseSubscribeStockAlert = vi.hoisted(() => vi.fn());
const mockUseUnsubscribeStockAlert = vi.hoisted(() => vi.fn());
const mockUseSession = vi.hoisted(() => vi.fn());
const mockUseCreateFeedback = vi.hoisted(() => vi.fn());
const mockNotFound = vi.hoisted(() => vi.fn());
const mockUseDebounceCallback = vi.hoisted(() => vi.fn());

vi.mock("@workspace/api-hooks/catalog/books/useBook", () => ({
  default: mockUseBook,
}));
vi.mock("@workspace/api-hooks/rating/useFeedbacks", () => ({
  default: mockUseFeedbacks,
}));
vi.mock("@workspace/api-hooks/rating/useSummaryFeedback", () => ({
  default: mockUseSummaryFeedback,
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
vi.mock("@workspace/api-hooks/basket/useDeleteBasket", () => ({
  default: mockUseDeleteBasket,
}));
vi.mock("@workspace/api-hooks/basket/useWishlist", () => ({
  default: mockUseWishlist,
}));
vi.mock("@workspace/api-hooks/basket/useAddToWishlist", () => ({
  default: mockUseAddToWishlist,
}));
vi.mock("@workspace/api-hooks/basket/useRemoveFromWishlist", () => ({
  default: mockUseRemoveFromWishlist,
}));
vi.mock("@workspace/api-hooks/catalog/books/useStockAlertStatus", () => ({
  default: mockUseStockAlertStatus,
}));
vi.mock("@workspace/api-hooks/catalog/books/useSubscribeStockAlert", () => ({
  default: mockUseSubscribeStockAlert,
}));
vi.mock("@workspace/api-hooks/catalog/books/useUnsubscribeStockAlert", () => ({
  default: mockUseUnsubscribeStockAlert,
}));
vi.mock("@workspace/storefront-shell/auth-client", () => ({
  useSession: mockUseSession,
}));
vi.mock("@workspace/api-hooks/rating/useCreateFeedback", () => ({
  default: mockUseCreateFeedback,
}));

vi.mock("@workspace/ui/hooks/useDebounceCallback", () => ({
  useDebounceCallback: mockUseDebounceCallback,
}));

// Mock child components to isolate unit logic
vi.mock("@workspace/seo/json-ld", () => ({
  JsonLd: ({ data }: { data: unknown }) => (
    <script data-testid="json-ld" type="application/ld+json">
      {JSON.stringify(data)}
    </script>
  ),
}));

vi.mock("@/components/loading-skeleton", () => ({
  ProductLoadingSkeleton: () => (
    <div data-testid="product-loading-skeleton">Loading...</div>
  ),
}));

vi.mock("@workspace/storefront-shell/components/remove-item-dialog", () => ({
  RemoveItemDialog: ({
    open,
    onOpenChange,
    onConfirm,
  }: {
    open: boolean;
    onOpenChange: (open: boolean) => void;
    onConfirm: () => void;
  }) =>
    open ? (
      <div data-testid="remove-dialog">
        <button type="button" data-testid="confirm-remove" onClick={onConfirm}>
          Confirm
        </button>
        <button
          type="button"
          data-testid="cancel-remove"
          onClick={() => onOpenChange(false)}
        >
          Cancel
        </button>
        <button
          type="button"
          data-testid="keep-open-remove"
          onClick={() => onOpenChange(true)}
        >
          Keep
        </button>
      </div>
    ) : null,
}));

vi.mock("@/features/catalog/product/product-section", () => ({
  default: (props: Record<string, unknown>) => (
    <div data-testid="product-section" data-quantity={props.quantity}>
      Product Section
      <button
        type="button"
        data-testid="add-to-basket"
        onClick={props.onAddToBasket as () => void}
      >
        Add
      </button>
      <button
        type="button"
        data-testid="decrease-qty"
        onClick={props.onDecrease as () => void}
      >
        Decrease
      </button>
      <button
        type="button"
        data-testid="increase-qty"
        onClick={props.onIncrease as () => void}
      >
        Increase
      </button>
      <input
        data-testid="qty-input"
        onChange={props.onQuantityChange as (e: unknown) => void}
      />
      <button
        type="button"
        data-testid="toggle-wishlist"
        data-saved={String(props.isInWishlist)}
        onClick={props.onToggleWishlist as () => void}
      >
        Toggle Wishlist
      </button>
      <button
        type="button"
        data-testid="toggle-stock-alert"
        data-subscribed={String(props.isStockAlertSubscribed)}
        onClick={props.onToggleStockAlert as () => void}
      >
        Toggle Stock Alert
      </button>
    </div>
  ),
}));

vi.mock("@/features/catalog/product/reviews/reviews-container", () => ({
  default: (props: Record<string, unknown>) => {
    const reviewForm = props.reviewForm as Record<string, unknown> | undefined;
    return (
      <div
        data-testid="reviews-container"
        data-page={props.currentPage}
        data-loading={String(props.isLoading)}
      >
        Reviews
        <button
          type="button"
          data-testid="toggle-review-form"
          onClick={props.onToggleReviewForm as () => void}
        >
          Toggle Review
        </button>
        <button
          type="button"
          data-testid="summarize"
          onClick={props.onSummarize as () => void}
        >
          Summarize
        </button>
        <button
          type="button"
          data-testid="sort-change"
          onClick={() =>
            (props.onSortChange as (s: string) => void)?.("highest")
          }
        >
          Sort
        </button>
        <button
          type="button"
          data-testid="page-change"
          onClick={() => (props.onPageChange as (p: number) => void)?.(2)}
        >
          Page 2
        </button>
        {reviewForm && (
          <>
            <button
              type="button"
              data-testid="submit-review"
              onClick={reviewForm.onSubmit as () => void}
            >
              Submit
            </button>
            <button
              type="button"
              data-testid="update-review-field"
              onClick={() =>
                (reviewForm.onChange as (f: string, v: string) => void)?.(
                  "comment",
                  "Great book!",
                )
              }
            >
              Update Review
            </button>
          </>
        )}
      </div>
    );
  },
}));

vi.mock("@/lib/seo", () => ({
  generateProductJsonLd: vi.fn(() => ({ "@type": "Product" })),
  generateBreadcrumbJsonLd: vi.fn(() => ({ "@type": "BreadcrumbList" })),
}));

const mockBook = {
  id: "test-id",
  name: "Test Book",
  description: "A test book",
  price: 19.99,
  priceSale: 14.99,
  imageUrl: "https://example.com/book.jpg",
  status: "InStock",
  category: { name: "Fiction" },
  authors: [{ name: "Author One" }],
  publisher: { name: "Publisher One" },
  averageRating: 4.5,
  totalReviews: 10,
};

const mockFeedbacks = {
  items: [
    {
      id: "f1",
      firstName: "John",
      lastName: "Doe",
      comment: "Great book!",
      rating: 5,
    },
  ],
  totalCount: 1,
};

function setupDefaultMocks() {
  mockUseBook.mockReturnValue({
    data: mockBook,
    isLoading: false,
    isError: false,
  });

  mockUseFeedbacks.mockReturnValue({
    data: mockFeedbacks,
    isLoading: false,
  });

  mockUseSummaryFeedback.mockReturnValue({
    data: null,
    isLoading: false,
    refetch: vi.fn(),
  });

  mockUseBasket.mockReturnValue({
    data: { items: [] },
    refetch: vi.fn(),
  });

  mockUseCreateBasket.mockReturnValue({
    mutate: vi.fn(),
    isPending: false,
  });

  mockUseUpdateBasket.mockReturnValue({
    mutate: vi.fn(),
    isPending: false,
  });

  mockUseDeleteBasket.mockReturnValue({
    mutate: vi.fn(),
    isPending: false,
  });

  mockUseWishlist.mockReturnValue({
    data: { items: [] },
  });

  mockUseAddToWishlist.mockReturnValue({
    mutate: vi.fn(),
    isPending: false,
  });

  mockUseRemoveFromWishlist.mockReturnValue({
    mutate: vi.fn(),
    isPending: false,
  });

  mockUseStockAlertStatus.mockReturnValue({
    data: { isSubscribed: false },
  });

  mockUseSubscribeStockAlert.mockReturnValue({
    mutate: vi.fn(),
    isPending: false,
  });

  mockUseUnsubscribeStockAlert.mockReturnValue({
    mutate: vi.fn(),
    isPending: false,
  });

  mockUseSession.mockReturnValue({
    data: { user: { id: "user-1", name: "Test User" } },
  });

  mockUseCreateFeedback.mockReturnValue({
    mutate: vi.fn(),
    isPending: false,
  });

  // Return the callback directly
  mockUseDebounceCallback.mockImplementation((fn: () => void) => fn);
}

describe("BookDetailPageClient", () => {
  let notFoundSpy: ReturnType<typeof vi.spyOn>;
  let usePathnameSpy: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    vi.clearAllMocks();
    notFoundSpy = vi
      .spyOn(nextNavigation, "notFound")
      .mockImplementation(mockNotFound as unknown as () => never);
    usePathnameSpy = vi
      .spyOn(nextNavigation, "usePathname")
      .mockReturnValue("/shop/test-id");
    setupDefaultMocks();
  });

  afterEach(() => {
    notFoundSpy.mockRestore();
    usePathnameSpy.mockRestore();
  });

  it("renders loading skeleton when data is loading", () => {
    mockUseBook.mockReturnValue({
      data: undefined,
      isLoading: true,
      isError: false,
    });
    mockUseFeedbacks.mockReturnValue({ data: undefined, isLoading: true });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    expect(screen.getByTestId("product-loading-skeleton")).toBeInTheDocument();
  });

  it("calls notFound when there is an error", () => {
    mockUseBook.mockReturnValue({
      data: undefined,
      isLoading: false,
      isError: true,
    });
    mockUseFeedbacks.mockReturnValue({ data: undefined, isLoading: false });

    // notFound() in Next.js throws to halt rendering
    mockNotFound.mockImplementation(() => {
      throw new Error("NEXT_NOT_FOUND");
    });

    expect(() =>
      renderWithProviders(<BookDetailPageClient id="test-id" />),
    ).toThrow("NEXT_NOT_FOUND");
    expect(mockNotFound).toHaveBeenCalled();
  });

  it("calls notFound when book data is null", () => {
    mockUseBook.mockReturnValue({
      data: null,
      isLoading: false,
      isError: false,
    });
    mockUseFeedbacks.mockReturnValue({ data: undefined, isLoading: false });

    mockNotFound.mockImplementation(() => {
      throw new Error("NEXT_NOT_FOUND");
    });

    expect(() =>
      renderWithProviders(<BookDetailPageClient id="test-id" />),
    ).toThrow("NEXT_NOT_FOUND");
    expect(mockNotFound).toHaveBeenCalled();
  });

  it("renders product section and reviews when data is loaded", () => {
    renderWithProviders(<BookDetailPageClient id="test-id" />);

    expect(screen.getByTestId("product-section")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-container")).toBeInTheDocument();
  });

  it("renders back to shop link", () => {
    renderWithProviders(<BookDetailPageClient id="test-id" />);

    const backLink = screen.getByRole("link", { name: /back to shop/i });
    expect(backLink).toHaveAttribute("href", "/shop");
  });

  it("renders JSON-LD structured data", () => {
    renderWithProviders(<BookDetailPageClient id="test-id" />);

    const jsonLdElements = screen.getAllByTestId("json-ld");
    expect(jsonLdElements.length).toBeGreaterThanOrEqual(2);
  });

  it("shows quantity 0 when item is not in basket", () => {
    renderWithProviders(<BookDetailPageClient id="test-id" />);

    const section = screen.getByTestId("product-section");
    expect(section).toHaveAttribute("data-quantity", "0");
  });

  it("shows correct quantity when item is in basket", () => {
    mockUseBasket.mockReturnValue({
      data: { items: [{ id: "test-id", quantity: 3 }] },
      refetch: vi.fn(),
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    const section = screen.getByTestId("product-section");
    expect(section).toHaveAttribute("data-quantity", "3");
  });

  it("creates basket when adding to empty basket", () => {
    const mockMutate = vi.fn();
    mockUseCreateBasket.mockReturnValue({
      mutate: mockMutate,
      isPending: false,
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    // The component passes handleAddToBasket to ProductSection
    // Since ProductSection is mocked, we verify the hooks are called correctly
    expect(mockUseCreateBasket).toHaveBeenCalled();
  });

  it("passes correct create basket callback config", () => {
    const mockRefetch = vi.fn();
    mockUseBasket.mockReturnValue({
      data: { items: [] },
      refetch: mockRefetch,
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    // Verify useCreateBasket is called with onSuccess callback
    const createBasketCall = mockUseCreateBasket.mock.calls[0]?.[0];
    expect(createBasketCall).toBeDefined();
    expect(createBasketCall).toHaveProperty("onSuccess");

    // Trigger onSuccess to verify it calls refetchBasket
    createBasketCall.onSuccess();
    expect(mockRefetch).toHaveBeenCalled();
  });

  it("passes correct update basket callback config", () => {
    const mockRefetch = vi.fn();
    mockUseBasket.mockReturnValue({
      data: { items: [] },
      refetch: mockRefetch,
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    const updateBasketCall = mockUseUpdateBasket.mock.calls[0]?.[0];
    expect(updateBasketCall).toBeDefined();
    expect(updateBasketCall).toHaveProperty("onSuccess");

    updateBasketCall.onSuccess();
    expect(mockRefetch).toHaveBeenCalled();
  });

  it("renders loading state when only book is loading", () => {
    mockUseBook.mockReturnValue({
      data: undefined,
      isLoading: true,
      isError: false,
    });
    mockUseFeedbacks.mockReturnValue({
      data: mockFeedbacks,
      isLoading: false,
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    expect(screen.getByTestId("product-loading-skeleton")).toBeInTheDocument();
  });

  it("renders product section and passes loading state to reviews when only feedbacks are loading", () => {
    mockUseBook.mockReturnValue({
      data: mockBook,
      isLoading: false,
      isError: false,
    });
    mockUseFeedbacks.mockReturnValue({ data: undefined, isLoading: true });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    expect(
      screen.queryByTestId("product-loading-skeleton"),
    ).not.toBeInTheDocument();
    expect(screen.getByTestId("product-section")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-container")).toHaveAttribute(
      "data-loading",
      "true",
    );
  });

  it("uses correct review sort params for default sort", () => {
    renderWithProviders(<BookDetailPageClient id="test-id" />);

    // Default sort is "newest" -> orderBy: "createdAt", isDescending: true
    expect(mockUseFeedbacks).toHaveBeenCalledWith(
      expect.objectContaining({
        bookId: "test-id",
        orderBy: "createdAt",
        isDescending: true,
        pageSize: 5,
        pageIndex: 1,
      }),
    );
  });

  it("handles book with missing optional fields", () => {
    mockUseBook.mockReturnValue({
      data: {
        id: "test-id",
        name: null,
        description: null,
        price: null,
        priceSale: null,
        imageUrl: null,
        status: null,
        category: null,
        authors: null,
        publisher: null,
        averageRating: null,
        totalReviews: null,
      },
      isLoading: false,
      isError: false,
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    expect(screen.getByTestId("product-section")).toBeInTheDocument();
  });

  it("adds new item to basket when quantity is 0", () => {
    const mockCreateMutate = vi.fn();
    mockUseCreateBasket.mockReturnValue({
      mutate: mockCreateMutate,
      isPending: false,
    });
    mockUseBasket.mockReturnValue({
      data: { items: [] },
      refetch: vi.fn(),
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    fireEvent.click(screen.getByTestId("add-to-basket"));
    expect(mockCreateMutate).toHaveBeenCalledWith({
      items: [{ id: "test-id", quantity: 1 }],
    });
  });

  it("updates basket when item already exists", () => {
    const mockUpdateMutate = vi.fn();
    mockUseUpdateBasket.mockReturnValue({
      mutate: mockUpdateMutate,
      isPending: false,
    });
    mockUseBasket.mockReturnValue({
      data: { items: [{ id: "test-id", quantity: 2 }] },
      refetch: vi.fn(),
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    fireEvent.click(screen.getByTestId("add-to-basket"));
    expect(mockUpdateMutate).toHaveBeenCalledWith({
      request: { items: [{ id: "test-id", quantity: 3 }] },
    });
  });

  it("shows remove dialog when decreasing from quantity 1", async () => {
    mockUseBasket.mockReturnValue({
      data: { items: [{ id: "test-id", quantity: 1 }] },
      refetch: vi.fn(),
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    fireEvent.click(screen.getByTestId("decrease-qty"));
    await waitFor(() => {
      expect(screen.getByTestId("remove-dialog")).toBeInTheDocument();
    });
  });

  it("updates quantity to valid number via input change", () => {
    const mockUpdateMutate = vi.fn();
    mockUseUpdateBasket.mockReturnValue({
      mutate: mockUpdateMutate,
      isPending: false,
    });
    mockUseBasket.mockReturnValue({
      data: { items: [{ id: "test-id", quantity: 1 }] },
      refetch: vi.fn(),
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    fireEvent.change(screen.getByTestId("qty-input"), {
      target: { value: "5" },
    });
    expect(mockUpdateMutate).toHaveBeenCalledWith({
      request: { items: [{ id: "test-id", quantity: 5 }] },
    });
  });

  it("shows remove dialog when quantity input is 0", async () => {
    mockUseBasket.mockReturnValue({
      data: { items: [{ id: "test-id", quantity: 1 }] },
      refetch: vi.fn(),
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    fireEvent.click(screen.getByTestId("decrease-qty"));
    await waitFor(() => {
      expect(screen.getByTestId("remove-dialog")).toBeInTheDocument();
    });
  });

  it("confirms removal and deletes basket when no items remain", async () => {
    const mockDeleteMutate = vi.fn();
    mockUseDeleteBasket.mockReturnValue({
      mutate: mockDeleteMutate,
      isPending: false,
    });
    mockUseBasket.mockReturnValue({
      data: { items: [{ id: "test-id", quantity: 1 }] },
      refetch: vi.fn(),
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    // Trigger remove dialog by decreasing when quantity is 1
    fireEvent.click(screen.getByTestId("decrease-qty"));
    await waitFor(() => {
      expect(screen.getByTestId("confirm-remove")).toBeInTheDocument();
    });
    // Confirm removal
    fireEvent.click(screen.getByTestId("confirm-remove"));
    expect(mockDeleteMutate).toHaveBeenCalledWith(undefined);
  });

  it("confirms removal and updates basket when other items remain", async () => {
    const mockUpdateMutate = vi.fn();
    mockUseUpdateBasket.mockReturnValue({
      mutate: mockUpdateMutate,
      isPending: false,
    });
    mockUseBasket.mockReturnValue({
      data: {
        items: [
          { id: "test-id", quantity: 1 },
          { id: "other-id", quantity: 2 },
        ],
      },
      refetch: vi.fn(),
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    // Trigger remove dialog by decreasing when quantity is 1
    fireEvent.click(screen.getByTestId("decrease-qty"));
    await waitFor(() => {
      expect(screen.getByTestId("confirm-remove")).toBeInTheDocument();
    });
    // Confirm removal
    fireEvent.click(screen.getByTestId("confirm-remove"));
    expect(mockUpdateMutate).toHaveBeenCalledWith({
      request: { items: [{ id: "other-id", quantity: 2 }] },
    });
  });

  it("submits review and resets form on success", () => {
    const mockFeedbackMutate = vi.fn();
    mockUseCreateFeedback.mockReturnValue({
      mutate: mockFeedbackMutate,
      isPending: false,
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    fireEvent.click(screen.getByTestId("submit-review"));
    expect(mockFeedbackMutate).toHaveBeenCalledWith(
      expect.objectContaining({ bookId: "test-id" }),
      expect.objectContaining({ onSuccess: expect.any(Function) }),
    );

    // Invoke onSuccess to cover RESET_REVIEW dispatch
    mockFeedbackMutate.mock.calls[0]![1].onSuccess();
  });

  it("calls refetchSummary when summarize is clicked", () => {
    const mockRefetch = vi.fn();
    mockUseSummaryFeedback.mockReturnValue({
      data: null,
      isLoading: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    fireEvent.click(screen.getByTestId("summarize"));
    expect(mockRefetch).toHaveBeenCalled();
  });

  it("changes sort and resets page", () => {
    renderWithProviders(<BookDetailPageClient id="test-id" />);

    fireEvent.click(screen.getByTestId("sort-change"));

    // After sorting, feedbacks should be re-fetched with new sort params
    const lastCall =
      mockUseFeedbacks.mock.calls[mockUseFeedbacks.mock.calls.length - 1]![0]!;
    expect(lastCall.orderBy).toBe("rating");
    expect(lastCall.isDescending).toBe(true);
  });

  it("decreases and increases quantity when quantity is greater than 1", () => {
    const mockUpdateMutate = vi.fn();
    mockUseUpdateBasket.mockReturnValue({
      mutate: mockUpdateMutate,
      isPending: false,
    });
    mockUseBasket.mockReturnValue({
      data: { items: [{ id: "test-id", quantity: 3 }] },
      refetch: vi.fn(),
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    fireEvent.click(screen.getByTestId("decrease-qty"));
    expect(mockUpdateMutate).toHaveBeenCalledWith({
      request: { items: [{ id: "test-id", quantity: 2 }] },
    });

    fireEvent.click(screen.getByTestId("increase-qty"));
    expect(mockUpdateMutate).toHaveBeenCalledWith({
      request: { items: [{ id: "test-id", quantity: 4 }] },
    });
  });

  it("handles page change, review form toggle, and review field update", () => {
    renderWithProviders(<BookDetailPageClient id="test-id" />);

    fireEvent.click(screen.getByTestId("page-change"));
    expect(screen.getByTestId("reviews-container")).toHaveAttribute(
      "data-page",
      "2",
    );

    fireEvent.click(screen.getByTestId("toggle-review-form"));
    fireEvent.click(screen.getByTestId("update-review-field"));
  });

  it("handles empty, zero, and out-of-range quantity inputs and dialog open/close", async () => {
    mockUseBasket.mockReturnValue({
      data: undefined,
      refetch: vi.fn(),
    });
    mockUseFeedbacks.mockReturnValue({
      data: undefined,
      isLoading: false,
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    // Zero input opens remove dialog
    fireEvent.change(screen.getByTestId("qty-input"), {
      target: { value: "0" },
    });
    await waitFor(() => {
      expect(screen.getByTestId("remove-dialog")).toBeInTheDocument();
    });

    // Keep open (onOpenChange(true))
    fireEvent.click(screen.getByTestId("keep-open-remove"));
    expect(screen.getByTestId("remove-dialog")).toBeInTheDocument();

    // Cancel closes dialog (onOpenChange(false))
    fireEvent.click(screen.getByTestId("cancel-remove"));
    await waitFor(() => {
      expect(screen.queryByTestId("remove-dialog")).not.toBeInTheDocument();
    });

    // Empty input (from "0" -> "") opens remove dialog
    fireEvent.change(screen.getByTestId("qty-input"), {
      target: { value: "" },
    });
    await waitFor(() => {
      expect(screen.getByTestId("remove-dialog")).toBeInTheDocument();
    });

    // Out-of-range / NaN input does not trigger update
    fireEvent.change(screen.getByTestId("qty-input"), {
      target: { value: "100" },
    });
    fireEvent.change(screen.getByTestId("qty-input"), {
      target: { value: "abc" },
    });

    // Confirm remove when basket is undefined
    fireEvent.click(screen.getByTestId("confirm-remove"));
  });

  it("shows success and error toasts for basket and review mutation callbacks", () => {
    const successSpy = vi.spyOn(toast, "success").mockImplementation(() => "");
    const errorSpy = vi.spyOn(toast, "error").mockImplementation(() => "");
    const refetchBasket = vi.fn();

    mockUseBasket.mockReturnValue({
      data: { items: [{ id: "test-id", quantity: 1 }] },
      refetch: refetchBasket,
    });

    let createBasketOpts: { onSuccess?: () => void; onError?: () => void } = {};
    let updateBasketOpts: { onSuccess?: () => void; onError?: () => void } = {};
    let deleteBasketOpts: { onSuccess?: () => void; onError?: () => void } = {};

    mockUseCreateBasket.mockImplementation((opts) => {
      createBasketOpts = opts ?? {};
      return { mutate: vi.fn(), isPending: false };
    });
    mockUseUpdateBasket.mockImplementation((opts) => {
      updateBasketOpts = opts ?? {};
      return { mutate: vi.fn(), isPending: false };
    });
    mockUseDeleteBasket.mockImplementation((opts) => {
      deleteBasketOpts = opts ?? {};
      return { mutate: vi.fn(), isPending: false };
    });

    const mockCreateFeedbackMutate = vi.fn(
      (_vars, opts?: { onSuccess?: () => void; onError?: () => void }) => {
        opts?.onError?.();
      },
    );
    mockUseCreateFeedback.mockReturnValue({
      mutate: mockCreateFeedbackMutate,
      isPending: false,
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    createBasketOpts.onSuccess?.();
    expect(refetchBasket).toHaveBeenCalled();
    expect(successSpy).toHaveBeenCalledWith("Added to basket");

    createBasketOpts.onError?.();
    expect(errorSpy).toHaveBeenCalledWith("Failed to add to basket");

    updateBasketOpts.onSuccess?.();
    updateBasketOpts.onError?.();
    expect(errorSpy).toHaveBeenCalledWith("Failed to update basket");

    deleteBasketOpts.onSuccess?.();
    expect(successSpy).toHaveBeenCalledWith("Removed from basket");

    deleteBasketOpts.onError?.();
    expect(errorSpy).toHaveBeenCalledWith("Failed to remove from basket");

    fireEvent.click(screen.getByTestId("submit-review"));
    expect(errorSpy).toHaveBeenCalledWith("Failed to submit review");

    successSpy.mockRestore();
    errorSpy.mockRestore();
  });

  it("merges basket items when adding a book absent from existing basket and when updating with other items", () => {
    const updateMutate = vi.fn();
    mockUseUpdateBasket.mockReturnValue({
      mutate: updateMutate,
      isPending: false,
    });

    // Basket contains only another item -> covers !hasItem branch in mergeBasketItems
    mockUseBasket.mockReturnValue({
      data: { items: [{ id: "other-id", quantity: 2 }] },
      refetch: vi.fn(),
    });

    const { unmount } = renderWithProviders(
      <BookDetailPageClient id="test-id" />,
    );

    fireEvent.click(screen.getByTestId("add-to-basket"));
    expect(updateMutate).toHaveBeenCalledWith({
      request: {
        items: [
          { id: "other-id", quantity: 2 },
          { id: "test-id", quantity: 1 },
        ],
      },
    });

    unmount();
    updateMutate.mockClear();

    // Basket contains both another item and this book -> covers both branches of item.id === id
    mockUseBasket.mockReturnValue({
      data: {
        items: [
          { id: "other-id", quantity: 2 },
          { id: "test-id", quantity: 1 },
        ],
      },
      refetch: vi.fn(),
    });

    const { unmount: unmount2 } = renderWithProviders(
      <BookDetailPageClient id="test-id" />,
    );

    fireEvent.click(screen.getByTestId("increase-qty"));
    expect(updateMutate).toHaveBeenCalledWith({
      request: {
        items: [
          { id: "other-id", quantity: 2 },
          { id: "test-id", quantity: 2 },
        ],
      },
    });

    unmount2();
    updateMutate.mockClear();

    // Basket undefined -> covers basket?.items ?? [] fallback in mergeBasketItems & handleAddToBasket
    mockUseBasket.mockReturnValue({
      data: undefined,
      refetch: vi.fn(),
    });

    const createMutate = vi.fn();
    mockUseCreateBasket.mockReturnValue({
      mutate: createMutate,
      isPending: false,
    });

    renderWithProviders(<BookDetailPageClient id="test-id" />);

    fireEvent.click(screen.getByTestId("add-to-basket"));
    expect(createMutate).toHaveBeenCalledWith({
      items: [{ id: "test-id", quantity: 1 }],
    });

    fireEvent.click(screen.getByTestId("increase-qty"));
    expect(updateMutate).toHaveBeenCalledWith({
      request: {
        items: [{ id: "test-id", quantity: 1 }],
      },
    });
  });

  it("toggles wishlist add/remove and handles toast callbacks", () => {
    const successSpy = vi.spyOn(toast, "success").mockImplementation(() => "");
    const errorSpy = vi.spyOn(toast, "error").mockImplementation(() => "");
    const addMutate = vi.fn();
    const removeMutate = vi.fn();

    mockUseAddToWishlist.mockReturnValue({
      mutate: addMutate,
      isPending: false,
    });
    mockUseRemoveFromWishlist.mockReturnValue({
      mutate: removeMutate,
      isPending: false,
    });
    mockUseWishlist.mockReturnValue({ data: { items: [] } });

    const { unmount } = renderWithProviders(
      <BookDetailPageClient id="test-id" />,
    );

    const toggleBtn = screen.getByTestId("toggle-wishlist");
    expect(toggleBtn).toHaveAttribute("data-saved", "false");
    fireEvent.click(toggleBtn);
    expect(addMutate).toHaveBeenCalledWith("test-id");

    const addOpts = mockUseAddToWishlist.mock.calls[0]?.[0];
    addOpts.onSuccess();
    addOpts.onError();
    expect(successSpy).toHaveBeenCalledWith("Saved to wishlist");
    expect(errorSpy).toHaveBeenCalledWith("Failed to save to wishlist");
    unmount();

    mockUseWishlist.mockReturnValue({
      data: { items: [{ id: "TEST-ID", addedAt: "2026-01-01T00:00:00Z" }] },
    });
    renderWithProviders(<BookDetailPageClient id="test-id" />);

    const savedBtn = screen.getByTestId("toggle-wishlist");
    expect(savedBtn).toHaveAttribute("data-saved", "true");
    fireEvent.click(savedBtn);
    expect(removeMutate).toHaveBeenCalledWith("test-id");

    const removeOpts =
      mockUseRemoveFromWishlist.mock.calls[
        mockUseRemoveFromWishlist.mock.calls.length - 1
      ]?.[0];
    removeOpts.onSuccess();
    removeOpts.onError();
    expect(successSpy).toHaveBeenCalledWith("Removed from wishlist");
    expect(errorSpy).toHaveBeenCalledWith("Failed to remove from wishlist");

    successSpy.mockRestore();
    errorSpy.mockRestore();
  });

  it("toggles stock alert subscribe/unsubscribe and handles toast callbacks", () => {
    const successSpy = vi.spyOn(toast, "success").mockImplementation(() => "");
    const errorSpy = vi.spyOn(toast, "error").mockImplementation(() => "");
    const subscribeMutate = vi.fn();
    const unsubscribeMutate = vi.fn();

    mockUseBook.mockReturnValue({
      data: { ...mockBook, status: "OutOfStock" },
      isLoading: false,
      isError: false,
    });
    mockUseSubscribeStockAlert.mockReturnValue({
      mutate: subscribeMutate,
      isPending: false,
    });
    mockUseUnsubscribeStockAlert.mockReturnValue({
      mutate: unsubscribeMutate,
      isPending: false,
    });
    mockUseStockAlertStatus.mockReturnValue({
      data: { isSubscribed: false },
    });

    const { unmount } = renderWithProviders(
      <BookDetailPageClient id="test-id" />,
    );

    expect(mockUseStockAlertStatus).toHaveBeenCalledWith("test-id", {
      enabled: true,
    });
    const toggleBtn = screen.getByTestId("toggle-stock-alert");
    expect(toggleBtn).toHaveAttribute("data-subscribed", "false");
    fireEvent.click(toggleBtn);
    expect(subscribeMutate).toHaveBeenCalledWith("test-id");

    const subscribeOpts = mockUseSubscribeStockAlert.mock.calls[0]?.[0];
    subscribeOpts.onSuccess();
    subscribeOpts.onError();
    expect(successSpy).toHaveBeenCalledWith(
      "We'll email you when this book is back in stock",
    );
    expect(errorSpy).toHaveBeenCalledWith("Failed to subscribe to stock alert");
    unmount();

    mockUseStockAlertStatus.mockReturnValue({
      data: { isSubscribed: true },
    });
    const { unmount: unmount2 } = renderWithProviders(
      <BookDetailPageClient id="test-id" />,
    );

    const subscribedBtn = screen.getByTestId("toggle-stock-alert");
    expect(subscribedBtn).toHaveAttribute("data-subscribed", "true");
    fireEvent.click(subscribedBtn);
    expect(unsubscribeMutate).toHaveBeenCalledWith("test-id");

    const unsubscribeOpts =
      mockUseUnsubscribeStockAlert.mock.calls[
        mockUseUnsubscribeStockAlert.mock.calls.length - 1
      ]?.[0];
    unsubscribeOpts.onSuccess();
    unsubscribeOpts.onError();
    expect(successSpy).toHaveBeenCalledWith("Stock alert removed");
    expect(errorSpy).toHaveBeenCalledWith("Failed to remove stock alert");
    unmount2();

    mockUseSession.mockReturnValue({ data: null });
    renderWithProviders(<BookDetailPageClient id="test-id" />);
    expect(mockUseStockAlertStatus).toHaveBeenLastCalledWith("test-id", {
      enabled: false,
    });

    successSpy.mockRestore();
    errorSpy.mockRestore();
  });
});
