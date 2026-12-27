"use client";

import type { ChangeEvent } from "react";

import ProductActions from "./product-actions";
import ProductImage from "./product-image";
import ProductInfo from "./product-info";

type ProductSectionProps = {
  book: {
    imageUrl?: string | null;
    name: string;
    priceSale?: number | null;
    category?: { name: string | null } | null;
    authors: Array<{ name: string | null }>;
    averageRating: number;
    totalReviews: number;
    price: number;
    status: string;
    description?: string | null;
    publisher?: { name: string | null } | null;
  };
  quantity: number;
  isAddingToBasket: boolean;
  onAddToBasket: () => void;
  onQuantityChange: (e: ChangeEvent<HTMLInputElement>) => void;
  onDecrease: () => void;
  onIncrease: () => void;
  isInWishlist?: boolean;
  isTogglingWishlist?: boolean;
  onToggleWishlist?: () => void;
  isStockAlertSubscribed?: boolean;
  isTogglingStockAlert?: boolean;
  onToggleStockAlert?: () => void;
};

export default function ProductSection({
  book,
  quantity,
  isAddingToBasket,
  onAddToBasket,
  onQuantityChange,
  onDecrease,
  onIncrease,
  isInWishlist,
  isTogglingWishlist,
  onToggleWishlist,
  isStockAlertSubscribed,
  isTogglingStockAlert,
  onToggleStockAlert,
}: Readonly<ProductSectionProps>) {
  return (
    <article
      className="mb-16 grid grid-cols-1 gap-12 md:grid-cols-2 lg:gap-20"
      itemScope
      itemType="https://schema.org/Book"
    >
      <ProductImage
        imageUrl={book.imageUrl ?? undefined}
        name={book.name}
        hasSale={!!book.priceSale}
      />

      <div className="flex flex-col">
        <ProductInfo
          category={book.category?.name ?? undefined}
          name={book.name}
          authors={book.authors.map((a) => ({ name: a.name || "" }))}
          averageRating={book.averageRating}
          totalReviews={book.totalReviews}
          price={book.price}
          priceSale={book.priceSale ?? undefined}
          status={book.status}
          description={book.description ?? undefined}
          publisher={book.publisher?.name ?? undefined}
        />

        <ProductActions
          quantity={quantity}
          status={book.status}
          isAddingToBasket={isAddingToBasket}
          onAddToBasket={onAddToBasket}
          onQuantityChange={onQuantityChange}
          onDecrease={onDecrease}
          onIncrease={onIncrease}
          isInWishlist={isInWishlist}
          isTogglingWishlist={isTogglingWishlist}
          onToggleWishlist={onToggleWishlist}
          isStockAlertSubscribed={isStockAlertSubscribed}
          isTogglingStockAlert={isTogglingStockAlert}
          onToggleStockAlert={onToggleStockAlert}
        />
      </div>
    </article>
  );
}
