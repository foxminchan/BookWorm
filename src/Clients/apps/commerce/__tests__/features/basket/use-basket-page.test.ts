import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useBasketPage } from "@/features/basket/use-basket-page";

const mockPush = vi.fn();
const mockUpdateMutate = vi.fn();
const mockDeleteMutate = vi.fn();
const mockCreateOrderMutate = vi.fn();
const mockToastSuccess = vi.fn();
const mockToastError = vi.fn();
const mockBasketState = vi.hoisted(() => ({
  basket: {
    id: "basket-1",
    items: [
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
    ],
  } as {
    id?: string;
    items: Array<{
      id: string;
      name: string;
      quantity: number;
      price: number;
      priceSale: number | null;
    }>;
  } | null,
  items: [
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
  ],
  isPending: false,
}));

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: mockPush }),
}));

vi.mock("@workspace/api-hooks/basket/useBasket", () => ({
  default: vi.fn(),
}));

vi.mock("@workspace/api-hooks/basket/useUpdateBasket", () => ({
  default: () => ({ mutate: mockUpdateMutate, isPending: false }),
}));

vi.mock("@workspace/api-hooks/basket/useDeleteBasket", () => ({
  default: () => ({ mutate: mockDeleteMutate, isPending: false }),
}));

vi.mock("@workspace/api-hooks/ordering/orders/useCreateOrder", () => ({
  default: () => ({ mutate: mockCreateOrderMutate, isPending: false }),
}));

vi.mock("@workspace/ui/components/sonner", () => ({
  toast: {
    success: (...args: unknown[]) => mockToastSuccess(...args),
    error: (...args: unknown[]) => mockToastError(...args),
  },
}));

vi.mock("jotai", async (importOriginal) => {
  const actual = await importOriginal<typeof import("jotai")>();
  return {
    ...actual,
    useAtomValue: (atomRef: { debugLabel?: string }) => {
      if (atomRef.debugLabel === "basketAtom") {
        return {
          isPending: mockBasketState.isPending,
          data: mockBasketState.basket,
        };
      }
      return mockBasketState.items;
    },
  };
});

vi.mock("@workspace/storefront-shell/atoms/basket-atom", () => ({
  basketAtom: { debugLabel: "basketAtom" },
  basketItemsAtom: { debugLabel: "basketItemsAtom" },
}));

describe("useBasketPage", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockBasketState.isPending = false;
    mockBasketState.items = [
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
    mockBasketState.basket = {
      id: "basket-1",
      items: mockBasketState.items,
    };
  });

  it("computes subtotal using priceSale when available and tracks quantity updates", () => {
    const { result } = renderHook(() => useBasketPage());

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
    const { result } = renderHook(() => useBasketPage());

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

    const { result } = renderHook(() => useBasketPage());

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
    const { result } = renderHook(() => useBasketPage());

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
    const { result } = renderHook(() => useBasketPage());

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
    mockBasketState.items = [
      {
        id: "book-1",
        name: "Clean Architecture",
        quantity: 1,
        price: 30,
        priceSale: null,
      },
    ];

    const { result } = renderHook(() => useBasketPage());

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
    const { result } = renderHook(() => useBasketPage());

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
    mockBasketState.basket = null;
    const { result } = renderHook(() => useBasketPage());

    act(() => {
      result.current.handleCheckout();
    });

    await waitFor(() => {
      expect(mockCreateOrderMutate).not.toHaveBeenCalled();
    });
  });
});
