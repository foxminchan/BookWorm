import type { ReactNode } from "react";
import { createElement } from "react";

import { act, renderHook, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { createStore, Provider } from "jotai";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { HTTPError } from "@workspace/api-client/client";
import {
  basketAtom,
  basketItemsAtom,
} from "@workspace/storefront-shell/atoms/basket-atom";
import type { BasketItem } from "@workspace/types/basket";

import BasketPageClient from "@/features/basket/basket-page-client";
import { useBasketPage } from "@/features/basket/use-basket-page";

import { renderWithProviders } from "../../utils/test-utils";

const mockPush = vi.fn();
const mockUpdateMutate = vi.fn();
const mockDeleteMutate = vi.fn();
const mockCreateOrderMutate = vi.fn();
const mockUseBasket = vi.fn();
const mockToastSuccess = vi.fn();
const mockToastError = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({
    push: mockPush,
  }),
}));

vi.mock("@workspace/api-hooks/basket/useBasket", () => ({
  default: () => mockUseBasket(),
}));

vi.mock("@workspace/api-hooks/basket/useUpdateBasket", () => ({
  default: () => ({ mutate: mockUpdateMutate, isPending: false }),
}));

vi.mock("@workspace/api-hooks/basket/useDeleteBasket", () => ({
  default: () => ({ mutate: mockDeleteMutate, isPending: false }),
}));

vi.mock("@workspace/api-hooks/ordering/orders/useCreateOrder", () => ({
  default: () => ({
    mutate: mockCreateOrderMutate,
    isPending: false,
  }),
}));

vi.mock("@workspace/ui/components/sonner", () => ({
  toast: {
    success: (...args: unknown[]) => mockToastSuccess(...args),
    error: (...args: unknown[]) => mockToastError(...args),
  },
}));

vi.mock("@workspace/storefront-shell/atoms/basket-atom", async () => {
  const { atom } = await import("jotai");
  const defaultItems: BasketItem[] = [
    {
      id: "book-1",
      name: "Clean Architecture",
      quantity: 1,
      price: 25,
      priceSale: null,
    },
  ];
  return {
    basketAtom: atom<{
      isPending: boolean;
      data: { id?: string; items: BasketItem[] } | null;
    }>({
      isPending: false,
      data: {
        id: "basket-1",
        items: defaultItems,
      },
    }),
    basketItemsAtom: atom<BasketItem[]>(defaultItems),
  };
});

function createProblemHttpError(
  status: number,
  title: string,
  detail: string,
): HTTPError {
  const response = new Response(JSON.stringify({ status, title, detail }), {
    status,
    headers: { "Content-Type": "application/problem+json" },
  });
  const request = new Request("http://localhost/ordering/api/v1/orders", {
    method: "POST",
  });
  return new HTTPError(response, request, {} as never);
}

function createDefaultItems(): BasketItem[] {
  return [
    {
      id: "book-1",
      name: "Clean Architecture",
      quantity: 2,
      price: 30,
      priceSale: 20,
    },
    {
      id: "book-2",
      name: "Domain-Driven Design",
      quantity: 1,
      price: 40,
      priceSale: null,
    },
  ];
}

function createWrapper(
  items: BasketItem[] = createDefaultItems(),
  basket: { id?: string; items: BasketItem[] } | null = {
    id: "basket-1",
    items,
  },
) {
  const store = createStore();
  store.set(basketAtom as never, { isPending: false, data: basket } as never);
  store.set(basketItemsAtom as never, items as never);
  return function Wrapper({ children }: { children: ReactNode }) {
    return createElement(Provider, { store }, children);
  };
}

describe("BasketPageClient", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockUseBasket.mockReturnValue({ isPending: false });
  });

  it("navigates to confirmation page on successful checkout", async () => {
    const user = userEvent.setup();
    mockCreateOrderMutate.mockImplementation((_basketId, options) => {
      options?.onSuccess?.("order-123");
    });

    renderWithProviders(<BasketPageClient />);

    await user.click(screen.getByRole("button", { name: /checkout/i }));

    expect(mockPush).toHaveBeenCalledWith(
      "/checkout/confirmation?orderId=order-123",
    );
  });

  it.each([
    {
      status: 422,
      title: "Cannot create order.",
      detail: "Cannot create an order from an empty basket.",
    },
    {
      status: 404,
      title: "Book not found.",
      detail: "Book with id book-1 not found.",
    },
    {
      status: 409,
      title: "Book is not available for purchase.",
      detail:
        "Book 'book-1' is not available for purchase (status: OutOfStock).",
    },
  ])(
    "displays ProblemDetails error alert when checkout fails with $status",
    async ({ status, title, detail }) => {
      const user = userEvent.setup();
      mockCreateOrderMutate.mockImplementation((_basketId, options) => {
        options?.onError?.(createProblemHttpError(status, title, detail));
      });

      renderWithProviders(<BasketPageClient />);

      await user.click(screen.getByRole("button", { name: /checkout/i }));

      await waitFor(() => {
        expect(screen.getByRole("alert")).toHaveTextContent(detail);
      });
      expect(mockPush).not.toHaveBeenCalled();
    },
  );
});

describe("useBasketPage", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockUseBasket.mockReturnValue({ isPending: false });
  });

  it("computes subtotal using priceSale when available and tracks quantity updates", () => {
    const { result } = renderHook(() => useBasketPage(), {
      wrapper: createWrapper(),
    });

    // 2 * 20 + 1 * 40 = 80
    expect(result.current.subtotal).toBe(80);
    expect(result.current.hasChanges).toBe(false);

    act(() => {
      result.current.updateQuantity("missing", 1);
    });
    expect(result.current.modifiedItems).toEqual({});

    act(() => {
      result.current.updateQuantity("book-2", -5);
    });
    expect(result.current.modifiedItems).toEqual({});

    act(() => {
      result.current.updateQuantity("book-1", 1);
    });
    expect(result.current.modifiedItems).toEqual({ "book-1": 1 });
    expect(result.current.hasChanges).toBe(true);
    expect(result.current.subtotal).toBe(100);

    // Reverting back to original removes entry
    act(() => {
      result.current.updateQuantity("book-1", -1);
    });
    expect(result.current.modifiedItems).toEqual({});
    expect(result.current.hasChanges).toBe(false);
  });

  it("saveAllQuantities opens remove dialog when an item reaches zero", () => {
    const { result } = renderHook(() => useBasketPage(), {
      wrapper: createWrapper(),
    });

    act(() => {
      result.current.updateQuantity("book-2", -1);
    });
    act(() => {
      result.current.saveAllQuantities();
    });

    expect(result.current.showRemoveDialog).toBe(true);
    expect(result.current.itemsToRemove).toHaveLength(1);
    expect(result.current.itemsToRemove[0]?.id).toBe("book-2");
  });

  it("saveAllQuantities calls updateBasket when no item is zero", () => {
    mockUpdateMutate.mockImplementation((_payload, opts) => {
      opts?.onSuccess?.();
    });

    const { result } = renderHook(() => useBasketPage(), {
      wrapper: createWrapper(),
    });

    act(() => {
      result.current.updateQuantity("book-1", 1);
    });
    act(() => {
      result.current.saveAllQuantities();
    });

    expect(mockUpdateMutate).toHaveBeenCalledTimes(1);
    expect(mockToastSuccess).toHaveBeenCalledWith("Basket updated");
    expect(result.current.modifiedItems).toEqual({});
  });

  it("applyChanges handles updateBasket error and deleteBasket success/error when all filtered out", () => {
    const { result } = renderHook(() => useBasketPage(), {
      wrapper: createWrapper(),
    });

    // updateBasket error path
    mockUpdateMutate.mockImplementation((_payload, opts) => {
      opts?.onError?.();
    });
    act(() => {
      result.current.applyChanges(false);
    });
    expect(mockToastError).toHaveBeenCalledWith("Failed to update basket");

    // Set all items to zero and filterZeroQuantity = true -> deleteBasket
    act(() => {
      result.current.updateQuantity("book-1", -2);
      result.current.updateQuantity("book-2", -1);
    });

    mockDeleteMutate.mockImplementation((_payload, opts) => {
      opts?.onSuccess?.();
    });
    act(() => {
      result.current.applyChanges(true);
    });
    expect(mockDeleteMutate).toHaveBeenCalledTimes(1);
    expect(mockToastSuccess).toHaveBeenCalledWith("Basket updated");

    mockDeleteMutate.mockImplementation((_payload, opts) => {
      opts?.onError?.();
    });
    act(() => {
      result.current.updateQuantity("book-1", -2);
      result.current.updateQuantity("book-2", -1);
    });
    act(() => {
      result.current.applyChanges(true);
    });
    expect(mockToastError).toHaveBeenCalledWith("Failed to update basket");
  });

  it("removeItem calls updateBasket when other items remain (success and error)", () => {
    const { result } = renderHook(() => useBasketPage(), {
      wrapper: createWrapper(),
    });

    act(() => {
      result.current.updateQuantity("book-1", 1);
    });

    mockUpdateMutate.mockImplementation((_payload, opts) => {
      opts?.onSuccess?.();
    });
    act(() => {
      result.current.removeItem("book-1");
    });

    expect(mockUpdateMutate).toHaveBeenCalledWith(
      { request: { items: [{ id: "book-2", quantity: 1 }] } },
      expect.any(Object),
    );
    expect(result.current.modifiedItems).toEqual({});
    expect(mockToastSuccess).toHaveBeenCalledWith("Item removed from basket");

    mockUpdateMutate.mockImplementation((_payload, opts) => {
      opts?.onError?.();
    });
    act(() => {
      result.current.removeItem("book-1");
    });
    expect(mockToastError).toHaveBeenCalledWith("Failed to remove item");
  });

  it("removeItem calls deleteBasket when removing the last item (success and error)", () => {
    const singleItem: BasketItem[] = [
      {
        id: "book-1",
        name: "Clean Architecture",
        quantity: 1,
        price: 30,
        priceSale: null,
      },
    ];

    const { result } = renderHook(() => useBasketPage(), {
      wrapper: createWrapper(singleItem),
    });

    mockDeleteMutate.mockImplementation((_payload, opts) => {
      opts?.onSuccess?.();
    });
    act(() => {
      result.current.removeItem("book-1");
    });
    expect(mockDeleteMutate).toHaveBeenCalledTimes(1);
    expect(mockToastSuccess).toHaveBeenCalledWith("Item removed from basket");

    mockDeleteMutate.mockImplementation((_payload, opts) => {
      opts?.onError?.();
    });
    act(() => {
      result.current.removeItem("book-1");
    });
    expect(mockToastError).toHaveBeenCalledWith("Failed to remove item");
  });

  it("clearBasket calls deleteBasket for both success and error paths", () => {
    const { result } = renderHook(() => useBasketPage(), {
      wrapper: createWrapper(),
    });

    mockDeleteMutate.mockImplementation((_payload, opts) => {
      opts?.onSuccess?.();
    });
    act(() => {
      result.current.clearBasket();
    });
    expect(mockToastSuccess).toHaveBeenCalledWith("Basket cleared");

    mockDeleteMutate.mockImplementation((_payload, opts) => {
      opts?.onError?.();
    });
    act(() => {
      result.current.clearBasket();
    });
    expect(mockToastError).toHaveBeenCalledWith("Failed to clear basket");
  });

  it("handleCheckout returns early when basket id is missing", async () => {
    const { result } = renderHook(() => useBasketPage(), {
      wrapper: createWrapper(createDefaultItems(), null),
    });

    act(() => {
      result.current.handleCheckout();
    });

    await waitFor(() => {
      expect(mockCreateOrderMutate).not.toHaveBeenCalled();
    });
  });
});
