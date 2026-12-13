import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { HTTPError } from "@workspace/api-client/client";

import BasketPageClient from "@/features/basket/basket-page-client";

import { renderWithProviders } from "../../utils/test-utils";

const mockPush = vi.fn();
const mockCreateOrderMutate = vi.fn();
const mockUseBasket = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({
    push: mockPush,
  }),
}));

vi.mock("@workspace/api-hooks/basket/useBasket", () => ({
  default: () => mockUseBasket(),
}));

vi.mock("@workspace/api-hooks/basket/useUpdateBasket", () => ({
  default: () => ({ mutate: vi.fn(), isPending: false }),
}));

vi.mock("@workspace/api-hooks/basket/useDeleteBasket", () => ({
  default: () => ({ mutate: vi.fn(), isPending: false }),
}));

vi.mock("@workspace/api-hooks/ordering/orders/useCreateOrder", () => ({
  default: () => ({
    mutate: mockCreateOrderMutate,
    isPending: false,
  }),
}));

vi.mock("@workspace/storefront-shell/atoms/basket-atom", async () => {
  const { atom } = await import("jotai");
  return {
    basketAtom: atom({
      isPending: false,
      data: {
        id: "basket-1",
        items: [
          {
            id: "book-1",
            name: "Clean Architecture",
            quantity: 1,
            price: 25,
            priceSale: null,
          },
        ],
      },
    }),
    basketItemsAtom: atom([
      {
        id: "book-1",
        name: "Clean Architecture",
        quantity: 1,
        price: 25,
        priceSale: null,
      },
    ]),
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
