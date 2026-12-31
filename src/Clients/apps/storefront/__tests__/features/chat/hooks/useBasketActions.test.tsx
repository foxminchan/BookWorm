import { JSX } from "react";

import { act, render, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { createWrapper } from "@/__tests__/utils/test-utils";
import { useBasketActions } from "@/features/chat/hooks/useBasketActions";

const registeredActions: Array<{
  name: string;
  description?: string;
  webmcp?: unknown;
  handler: (args: any) => Promise<any>;
  render: (args: any) => JSX.Element;
}> = [];

const { mockRequestConfirmation, mockCreate, mockUpdate, mockGet } = vi.hoisted(
  () => ({
    mockRequestConfirmation: vi.fn(),
    mockCreate: vi.fn(),
    mockUpdate: vi.fn(),
    mockGet: vi.fn(),
  }),
);

vi.mock("@copilotkit/react-core", () => ({
  useFrontendTool: vi.fn((config) => {
    registeredActions.push(config);
  }),
}));

vi.mock("@/features/chat/hooks/useBasketConfirmation", () => ({
  useBasketConfirmation: () => ({
    requestConfirmation: mockRequestConfirmation,
    confirmationDialog: <div data-testid="confirmation-dialog" />,
  }),
}));

vi.mock("@workspace/api-client/basket/baskets", () => ({
  default: {
    create: mockCreate,
    update: mockUpdate,
    get: mockGet,
  },
}));

describe("useBasketActions", () => {
  beforeEach(() => {
    registeredActions.length = 0;
    vi.clearAllMocks();
  });

  it("registers addToBasket and calls update after confirmation", async () => {
    mockRequestConfirmation.mockResolvedValue(true);
    mockGet.mockResolvedValue({ items: [] });
    mockUpdate.mockResolvedValue(undefined);

    renderHook(() => useBasketActions(), { wrapper: createWrapper() });

    const action = registeredActions.find((a) => a.name === "addToBasket");

    expect(action).toBeDefined();
    expect(action?.webmcp).toBe(true);

    await act(async () => {
      await action?.handler({
        bookId: "book-1",
        quantity: 2,
        bookTitle: "Book Title",
      });
    });

    expect(mockRequestConfirmation).toHaveBeenCalledWith(
      "book-1",
      2,
      "Book Title",
      undefined,
    );
    expect(mockUpdate).toHaveBeenCalledWith({
      items: [{ id: "book-1", quantity: 2 }],
    });
  });

  it("returns cancellation result when user does not confirm", async () => {
    mockRequestConfirmation.mockResolvedValue(false);

    renderHook(() => useBasketActions(), { wrapper: createWrapper() });

    const action = registeredActions.find((a) => a.name === "addToBasket");
    let result: unknown;

    await act(async () => {
      result = await action?.handler({ bookId: "book-1" });
    });

    expect(result).toEqual("Action cancelled by user");
    expect(mockUpdate).not.toHaveBeenCalled();
  });

  it("renders loading and success states for addToBasket", () => {
    renderHook(() => useBasketActions(), { wrapper: createWrapper() });

    const action = registeredActions.find((a) => a.name === "addToBasket");

    const loading = action?.render({ status: "executing" } as any);
    const { getByText, rerender } = render(loading ?? <div />);

    expect(getByText(/Adding to basket/i)).toBeInTheDocument();

    const success = action?.render({
      status: "complete",
      result: "Added item",
    } as any);

    rerender(success ?? <div />);

    expect(getByText(/Added item/)).toBeInTheDocument();
  });

  it("computes totals in viewBasket handler", async () => {
    mockGet.mockResolvedValue({
      items: [
        { id: "1", name: "One", price: 10, quantity: 2 },
        { id: "2", name: "Two", price: 5, priceSale: 4, quantity: 1 },
      ],
    });

    renderHook(() => useBasketActions(), { wrapper: createWrapper() });

    const action = registeredActions.find((a) => a.name === "viewBasket");

    expect(action).toBeDefined();
    expect(action?.webmcp).toEqual({
      annotations: {
        readOnlyHint: true,
      },
    });
    let result: unknown;

    await act(async () => {
      result = await action?.handler({});
    });

    expect(result).toEqual(
      JSON.stringify({
        items: [
          { id: "1", name: "One", price: 10, quantity: 2 },
          { id: "2", name: "Two", price: 5, priceSale: 4, quantity: 1 },
        ],
        totalPrice: 24,
        itemCount: 2,
      }),
    );
  });

  it("renders empty state for viewBasket", () => {
    renderHook(() => useBasketActions(), { wrapper: createWrapper() });

    const action = registeredActions.find((a) => a.name === "viewBasket");

    expect(action).toBeDefined();
    expect(action?.webmcp).toEqual({
      annotations: {
        readOnlyHint: true,
      },
    });

    const loading = action?.render({ status: "executing" } as any);
    const { getByText, rerender } = render(loading ?? <div />);

    expect(getByText(/Loading basket/i)).toBeInTheDocument();

    const empty = action?.render({
      status: "complete",
      result: JSON.stringify({ items: [], totalPrice: 0, itemCount: 0 }),
    } as any);

    rerender(empty ?? <div />);

    expect(getByText(/Your basket is empty/i)).toBeInTheDocument();
  });

  it("renders list state for viewBasket", () => {
    renderHook(() => useBasketActions(), { wrapper: createWrapper() });

    const action = registeredActions.find((a) => a.name === "viewBasket");

    expect(action).toBeDefined();
    expect(action?.webmcp).toEqual({
      annotations: {
        readOnlyHint: true,
      },
    });

    const result = JSON.stringify({
      items: [
        { id: "1", name: "One", price: 10, priceSale: undefined, quantity: 2 },
        { id: "2", name: "Two", price: 5, priceSale: 4, quantity: 1 },
      ],
      totalPrice: 24,
      itemCount: 2,
    });

    const view = action?.render({ status: "complete", result } as any);

    const { getByText } = render(view ?? <div />);

    expect(getByText(/Your Basket \(2 items\)/i)).toBeInTheDocument();
    expect(getByText(/One/)).toBeInTheDocument();
    expect(getByText(/Two/)).toBeInTheDocument();
    expect(getByText(/Total:/)).toBeInTheDocument();
  });

  it("exposes liveRegion with latest announcement", async () => {
    mockRequestConfirmation.mockResolvedValue(true);
    mockUpdate.mockResolvedValue({});

    const { result: hook } = renderHook(() => useBasketActions(), {
      wrapper: createWrapper(),
    });

    const action = registeredActions.find((a) => a.name === "addToBasket");

    await act(async () => {
      await action?.handler({
        bookId: "book-1",
        quantity: 1,
        bookTitle: "Basket Book",
      });
    });

    const { getByRole } = render(<>{hook.current.liveRegion}</>);

    expect(getByRole("status").textContent).toContain("Basket Book");
  });

  it("clears previous announcement timer on consecutive announcements and renders idle states", async () => {
    mockRequestConfirmation.mockResolvedValue(true);
    mockUpdate.mockResolvedValue({});
    mockGet.mockResolvedValue({ items: [] });

    renderHook(() => useBasketActions(), { wrapper: createWrapper() });

    const addAction = registeredActions.find((a) => a.name === "addToBasket");
    const viewAction = registeredActions.find((a) => a.name === "viewBasket");

    // Trigger two consecutive announcements without bookTitle to cover clearTimeout & bookSuffix fallback
    await act(async () => {
      await addAction?.handler({ bookId: "b1", quantity: 1 });
      await addAction?.handler({ bookId: "b2", quantity: 2 });
    });

    // Render idle states for both actions
    const addIdle = addAction?.render({ status: "inProgress" } as any);
    const viewIdle = viewAction?.render({ status: "inProgress" } as any);
    const { container: addIdleContainer } = render(addIdle ?? <div />);
    const { container: viewIdleContainer } = render(viewIdle ?? <div />);
    expect(addIdleContainer.firstChild).toBeNull();
    expect(viewIdleContainer.firstChild).toBeNull();

    // Render complete state without result for addToBasket
    const addCompleteNoResult = addAction?.render({
      status: "complete",
    } as any);
    const { container: addCompleteNoResultContainer } = render(
      addCompleteNoResult ?? <div />,
    );
    expect(addCompleteNoResultContainer.firstChild).toBeNull();

    // Render viewBasket with 1 item to cover singular "item"
    const singleView = viewAction?.render({
      status: "complete",
      result: JSON.stringify({
        items: [{ id: "1", name: "Solo", price: 10, quantity: 1 }],
        totalPrice: 10,
        itemCount: 1,
      }),
    } as any);
    const { getByText } = render(singleView ?? <div />);
    expect(getByText(/Your Basket \(1 item\)/i)).toBeInTheDocument();

    // Call viewBasket handler with empty items
    const emptyResult = await viewAction?.handler({});
    expect(JSON.parse(emptyResult).itemCount).toBe(0);
  });

  it("handles malformed JSON result in viewBasket render gracefully", () => {
    renderHook(() => useBasketActions(), { wrapper: createWrapper() });

    const viewAction = registeredActions.find((a) => a.name === "viewBasket");
    const invalidView = viewAction?.render({
      status: "complete",
      result: "not-valid-json",
    } as any);
    const { container } = render(invalidView ?? <div />);
    expect(container.firstChild).toBeNull();
  });

  it("creates a new basket when addToBasket receives 404 from get", async () => {
    mockRequestConfirmation.mockResolvedValue(true);
    mockGet.mockRejectedValue({ response: { status: 404 } });
    mockCreate.mockResolvedValue(undefined);

    renderHook(() => useBasketActions(), { wrapper: createWrapper() });
    const action = registeredActions.find((a) => a.name === "addToBasket");

    await act(async () => {
      await action?.handler({ bookId: "book-new", quantity: 1 });
    });

    expect(mockCreate).toHaveBeenCalledWith({
      items: [{ id: "book-new", quantity: 1 }],
    });
    expect(mockUpdate).not.toHaveBeenCalled();
  });

  it("increments quantity when adding an item that already exists in basket", async () => {
    mockRequestConfirmation.mockResolvedValue(true);
    mockGet.mockResolvedValue({
      items: [{ id: "book-1", quantity: 2 }],
    });
    mockUpdate.mockResolvedValue(undefined);

    renderHook(() => useBasketActions(), { wrapper: createWrapper() });
    const action = registeredActions.find((a) => a.name === "addToBasket");

    await act(async () => {
      await action?.handler({ bookId: "book-1", quantity: 3 });
    });

    expect(mockUpdate).toHaveBeenCalledWith({
      items: [{ id: "book-1", quantity: 5 }],
    });
  });

  it("rethrows non-404 errors in addToBasket and viewBasket", async () => {
    mockRequestConfirmation.mockResolvedValue(true);
    const serverError = { response: { status: 500 } };
    mockGet.mockRejectedValue(serverError);

    renderHook(() => useBasketActions(), { wrapper: createWrapper() });
    const addAction = registeredActions.find((a) => a.name === "addToBasket");
    const viewAction = registeredActions.find((a) => a.name === "viewBasket");

    await expect(
      addAction?.handler({ bookId: "book-1", quantity: 1 }),
    ).rejects.toBe(serverError);
    await expect(viewAction?.handler({})).rejects.toBe(serverError);
  });

  it("returns empty basket JSON when viewBasket receives 404", async () => {
    mockGet.mockRejectedValue({ response: { status: 404 } });

    renderHook(() => useBasketActions(), { wrapper: createWrapper() });
    const viewAction = registeredActions.find((a) => a.name === "viewBasket");

    const result = await viewAction?.handler({});
    expect(result).toBe(
      JSON.stringify({ items: [], totalPrice: 0, itemCount: 0 }),
    );
  });
});
