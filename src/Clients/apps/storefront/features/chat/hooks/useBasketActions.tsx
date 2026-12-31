import { useCallback, useEffect, useRef, useState } from "react";

import { useFrontendTool } from "@copilotkit/react-core";
import { useQueryClient } from "@tanstack/react-query";
import { toStandardJsonSchema } from "@valibot/to-json-schema";
import * as v from "valibot";

import basketApiClient from "@workspace/api-client/basket/baskets";
import { basketKeys } from "@workspace/api-hooks/keys";

import {
  AddToBasketToolStatus,
  ViewBasketToolResult,
} from "../basket-tool-results";
import { useBasketConfirmation } from "./useBasketConfirmation";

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
    render: ({ status, result }) => (
      <AddToBasketToolStatus status={status} result={result} />
    ),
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
    render: ({ status, result }) => (
      <ViewBasketToolResult status={status} result={result} />
    ),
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
