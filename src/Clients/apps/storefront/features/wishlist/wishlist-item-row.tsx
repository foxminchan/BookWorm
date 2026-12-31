"use client";

import Link from "next/link";

import { ShoppingBasket, Trash2 } from "lucide-react";

import type { WishlistItem } from "@workspace/types/basket";
import { Button } from "@workspace/ui/components/button";
import { Card, CardContent } from "@workspace/ui/components/card";
import { formatPrice } from "@workspace/utils/format";

export function WishlistItemRow({
  item,
  isRemoving,
  isAddingToBasket,
  onRemove,
  onAddToBasket,
}: Readonly<{
  item: WishlistItem;
  isRemoving: boolean;
  isAddingToBasket: boolean;
  onRemove: (bookId: string) => void;
  onAddToBasket: (bookId: string) => void;
}>) {
  const title = item.name || "Untitled book";
  const price = item.price ?? 0;
  const hasSale = typeof item.priceSale === "number" && item.priceSale > 0;

  return (
    <Card>
      <CardContent className="flex flex-col gap-4 p-5 sm:flex-row sm:items-center sm:justify-between">
        <div className="min-w-0 flex-1">
          <Link
            href={`/shop/${item.id}`}
            className="text-lg font-semibold text-foreground transition-colors hover:text-primary"
          >
            {title}
          </Link>
          <div className="mt-1 flex items-center gap-2 text-sm">
            {hasSale ? (
              <>
                <span className="font-semibold text-primary">
                  {formatPrice(item.priceSale!)}
                </span>
                <span className="text-muted-foreground line-through">
                  {formatPrice(price)}
                </span>
              </>
            ) : (
              <span className="font-medium text-foreground">
                {formatPrice(price)}
              </span>
            )}
          </div>
        </div>

        <div className="flex shrink-0 items-center gap-2">
          <Button
            type="button"
            size="sm"
            onClick={() => onAddToBasket(item.id)}
            disabled={isAddingToBasket}
            aria-label={`Add ${title} to basket`}
          >
            <ShoppingBasket className="mr-2 size-4" aria-hidden="true" />
            Add to Basket
          </Button>
          <Button
            type="button"
            variant="outline"
            size="icon"
            onClick={() => onRemove(item.id)}
            disabled={isRemoving}
            aria-label={`Remove ${title} from wishlist`}
          >
            <Trash2 className="size-4" aria-hidden="true" />
          </Button>
        </div>
      </CardContent>
    </Card>
  );
}
