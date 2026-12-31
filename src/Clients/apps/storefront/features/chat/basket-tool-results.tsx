import { Check } from "lucide-react";

import type { BasketItem } from "@workspace/types/basket";
import { formatPrice } from "@workspace/utils/format";

export type BasketToolResult = {
  items: BasketItem[];
  totalPrice: number;
  itemCount: number;
};

function parseBasketToolResult(result: string): BasketToolResult | null {
  try {
    return JSON.parse(result) as BasketToolResult;
  } catch {
    return null;
  }
}

export function AddToBasketToolStatus({
  status,
  result,
}: Readonly<{
  status: string;
  result?: string;
}>) {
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
}

export function ViewBasketToolResult({
  status,
  result,
}: Readonly<{
  status: string;
  result?: string;
}>) {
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
          <p className="text-sm text-muted-foreground">Your basket is empty</p>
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
}
