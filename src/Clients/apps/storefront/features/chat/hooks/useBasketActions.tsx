import { useCallback, useEffect, useRef, useState } from "react";

import { useFrontendTool } from "@copilotkit/react-core";
import { useQueryClient } from "@tanstack/react-query";
import { toStandardJsonSchema } from "@valibot/to-json-schema";
import { Check } from "lucide-react";
import * as v from "valibot";

import basketApiClient from "@workspace/api-client/basket/baskets";
import { basketKeys } from "@workspace/api-hooks/keys";
import type { BasketItem } from "@workspace/types/basket";
import { formatPrice } from "@workspace/utils/format";

import { useBasketConfirmation } from "./useBasketConfirmation";

type BasketToolResult = {
  items: BasketItem[];
  totalPrice: number;
  itemCount: number;
};

function isNotFoundError(error: unknown): boolean {
  return (
    typeof error === "object" &&
    error !== null &&
    "response" in error &&
    typeof error.response === "object" &&
    error.response !== null &&
    "status" in error.response &&
    error.response.status === 404
  );
}

function parseBasketToolResult(result: string): BasketToolResult | null {
  try {
    return JSON.parse(result) as BasketToolResult;
  } catch {
    return null;
  }
}

export function useBasketActions() {
  const queryClient = useQueryClient();
  const { requestConfirmation, confirmationDialog } = useBasketConfirmation();
  const [announcement, setAnnouncement] = useState<string>("");
  const clearTimerRef = useRef<ReturnType<typeof setTimeout>>(null);

  useEffect(() => {
    return () => {
      if (clearTimerRef.current) {
        clearTimeout(clearTimerRef.current);
      }
    };
  }, []);

  const announce = useCallback((message: string) => {
    if (clearTimerRef.current) {
      clearTimeout(clearTimerRef.current);
    }
    setAnnouncement(message);
    clearTimerRef.current = setTimeout(() => setAnnouncement(""), 3000);
  }, []);

  useFrontendTool({
    name: "addToBasket",
    description:
      "Add a book to the user's shopping basket. Use this when the user expresses interest in purchasing a book. Always requires user confirmation before adding.",
    parameters: toStandardJsonSchema(
      v.object({
        bookId: v.pipe(
          v.string(),
          v.description("The unique identifier of the book to add"),
        ),
        quantity: v.pipe(
          v.optional(v.number()),
          v.description("Number of copies to add (default 1)"),
        ),
        bookTitle: v.pipe(
          v.optional(v.string()),
          v.description("The title of the book (for confirmation display)"),
        ),
        price: v.pipe(
          v.optional(v.number()),
          v.description("The price of the book (for confirmation display)"),
        ),
      }),
    ),
    handler: async ({ bookId, quantity = 1, bookTitle, price }) => {
      // Request user confirmation before adding to basket (Human-in-the-Loop)
      const confirmed = await requestConfirmation(
        bookId,
        quantity,
        bookTitle,
        price,
      );

      if (!confirmed) {
        return "Action cancelled by user";
      }

      let existingItems: { id: string; quantity: number }[] = [];
      let hasBasket = false;

      try {
        const current = await basketApiClient.get();
        hasBasket = true;
        existingItems = current.items.map((item) => ({
          id: item.id,
          quantity: item.quantity,
        }));
      } catch (error) {
        if (!isNotFoundError(error)) {
          throw error;
        }
      }

      const existingIdx = existingItems.findIndex((i) => i.id === bookId);
      if (existingIdx >= 0) {
        existingItems[existingIdx] = {
          id: bookId,
          quantity: existingItems[existingIdx]!.quantity + quantity,
        };
      } else {
        existingItems.push({ id: bookId, quantity });
      }

      if (hasBasket) {
        await basketApiClient.update({ items: existingItems });
      } else {
        await basketApiClient.create({ items: existingItems });
      }
      await queryClient.invalidateQueries({ queryKey: basketKeys.detail() });

      const bookSuffix = bookTitle ? ` of ${bookTitle}` : "";
      const message = `Added ${quantity} ${quantity === 1 ? "copy" : "copies"}${bookSuffix} to basket`;
      announce(message);

      return message;
    },
    webmcp: true,
    render: ({ status, result }) => {
      if (status === "executing") {
        return (
          <div className="flex items-center gap-2 rounded-lg border bg-blue-50 p-3 dark:bg-blue-950">
            <div className="size-4 animate-spin rounded-full border-2 border-blue-600 border-t-transparent" />
            <span className="text-sm">Adding to basket...</span>
          </div>
        );
      }

      if (status === "complete" && result) {
        return (
          <div className="rounded-lg border bg-green-50 p-3 dark:bg-green-950">
            <div className="flex items-center gap-2">
              <Check className="size-5 text-green-600 dark:text-green-400" />
              <span className="text-sm font-medium">{result}</span>
            </div>
          </div>
        );
      }

      return <></>;
    },
  });

  useFrontendTool({
    name: "viewBasket",
    description:
      "Show the current contents of the user's shopping basket with all items and total price",
    parameters: toStandardJsonSchema(v.object({})),
    handler: async () => {
      try {
        const data = await basketApiClient.get();

        const totalPrice = data.items.reduce(
          (sum, item) => sum + (item.priceSale ?? item.price) * item.quantity,
          0,
        );

        return JSON.stringify({
          items: data.items,
          totalPrice,
          itemCount: data.items.length,
        });
      } catch (error) {
        if (isNotFoundError(error)) {
          return JSON.stringify({
            items: [],
            totalPrice: 0,
            itemCount: 0,
          });
        }
        throw error;
      }
    },
    webmcp: {
      annotations: {
        readOnlyHint: true,
      },
    },
    render: ({ status, result }) => {
      const parsedResult =
        status === "complete" && result ? parseBasketToolResult(result) : null;

      if (status === "executing") {
        return (
          <div className="flex items-center gap-2 rounded-lg border p-4">
            <div className="size-4 animate-spin rounded-full border-2 border-primary border-t-transparent" />
            <span className="text-sm">Loading basket...</span>
          </div>
        );
      }

      if (status === "complete" && parsedResult) {
        return (
          <div className="space-y-3 rounded-lg border p-4">
            <h3 className="font-semibold">
              Your Basket ({parsedResult.itemCount} item
              {parsedResult.itemCount === 1 ? "" : "s"})
            </h3>
            {parsedResult.items.length === 0 ? (
              <p className="text-sm text-muted-foreground">
                Your basket is empty
              </p>
            ) : (
              <>
                <div className="space-y-2">
                  {parsedResult.items.map((item: BasketItem) => (
                    <div
                      key={item.id}
                      className="flex items-center gap-3 rounded border p-2"
                    >
                      <div className="flex-1 text-sm">
                        <div className="font-medium">{item.name}</div>
                        <div className="text-xs text-muted-foreground">
                          Qty: {item.quantity} ×{" "}
                          {formatPrice(item.priceSale ?? item.price)}
                        </div>
                      </div>
                      <div className="font-semibold">
                        {formatPrice(
                          item.quantity * (item.priceSale ?? item.price),
                        )}
                      </div>
                    </div>
                  ))}
                </div>
                <div className="border-t pt-3">
                  <div className="flex justify-between font-bold">
                    <span>Total:</span>
                    <span>{formatPrice(parsedResult.totalPrice)}</span>
                  </div>
                </div>
              </>
            )}
          </div>
        );
      }

      return <></>;
    },
  });

  // Live region for screen reader announcements — rendered as JSX element
  // to avoid component identity changing and causing remounts on every render.
  const liveRegion = (
    <output aria-live="polite" aria-atomic="true" className="sr-only">
      {announcement}
    </output>
  );

  return { confirmationDialog, liveRegion };
}
