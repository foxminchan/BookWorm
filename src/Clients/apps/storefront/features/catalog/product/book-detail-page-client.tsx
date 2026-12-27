"use client";

import Link from "next/link";
import { notFound } from "next/navigation";

import { ArrowLeft } from "lucide-react";

import useBook from "@workspace/api-hooks/catalog/books/useBook";
import { JsonLd } from "@workspace/seo/json-ld";
import { RemoveItemDialog } from "@workspace/storefront-shell/components/remove-item-dialog";
import { Separator } from "@workspace/ui/components/separator";

import { ProductLoadingSkeleton } from "@/components/loading-skeleton";
import ProductSection from "@/features/catalog/product/product-section";
import ReviewsContainer from "@/features/catalog/product/reviews/reviews-container";
import { SimilarBooksSection } from "@/features/catalog/product/similar-books-section";
import { generateBreadcrumbJsonLd, generateProductJsonLd } from "@/lib/seo";

import { useBookBasket } from "./hooks/use-book-basket";
import { useBookReviews } from "./hooks/use-book-reviews";
import { useBookStockAlert } from "./hooks/use-book-stock-alert";
import { useBookWishlist } from "./hooks/use-book-wishlist";

type BookDetailPageClientProps = {
  id: string;
};

export default function BookDetailPageClient({
  id,
}: Readonly<BookDetailPageClientProps>) {
  // API hooks - these will use the hydrated data from the server
  const { data: book, isLoading: isLoadingBook, isError } = useBook(id);
  const basket = useBookBasket(id);
  const wishlist = useBookWishlist(id);
  const stockAlert = useBookStockAlert(id, book?.status === "OutOfStock");
  const reviews = useBookReviews(id);

  if (isLoadingBook) {
    return (
      <div className="container mx-auto grow px-4 py-8">
        <h1 className="sr-only">Loading Book Details</h1>
        <ProductLoadingSkeleton />
      </div>
    );
  }

  if (isError || !book) {
    notFound();
  }

  const productJsonLd = generateProductJsonLd(book, reviews.feedbacks);
  const breadcrumbJsonLd = generateBreadcrumbJsonLd([
    { name: "Home", url: "/" },
    { name: "Shop", url: "/shop" },
    { name: book.name || "Book", url: `/shop/${book.id}` },
  ]);

  return (
    <>
      {productJsonLd && <JsonLd data={productJsonLd} />}
      {breadcrumbJsonLd && <JsonLd data={breadcrumbJsonLd} />}

      <div className="container mx-auto grow px-4 py-8">
        <Link
          href="/shop"
          className="mb-8 inline-flex items-center text-sm text-muted-foreground transition-colors hover:text-primary"
          rel="prev"
        >
          <ArrowLeft className="mr-2 size-4" /> Back to Shop
        </Link>

        <ProductSection
          book={{
            imageUrl: book.imageUrl,
            name: book.name || "Book",
            priceSale: book.priceSale,
            category: book.category,
            authors: book.authors || [],
            averageRating: book.averageRating || 0,
            totalReviews: book.totalReviews || 0,
            price: book.price || 0,
            status: book.status || "",
            description: book.description,
            publisher: book.publisher,
          }}
          quantity={basket.quantity}
          isAddingToBasket={basket.isAddingToBasket}
          onAddToBasket={basket.handleAddToBasket}
          onQuantityChange={basket.handleQuantityChange}
          onDecrease={basket.handleQuantityDecreaseDebounced}
          onIncrease={basket.handleQuantityIncreaseDebounced}
          isInWishlist={wishlist.isInWishlist}
          isTogglingWishlist={wishlist.isTogglingWishlist}
          onToggleWishlist={wishlist.handleToggleWishlist}
          isStockAlertSubscribed={stockAlert.isStockAlertSubscribed}
          isTogglingStockAlert={stockAlert.isTogglingStockAlert}
          onToggleStockAlert={stockAlert.handleToggleStockAlert}
        />

        <Separator className="my-16" aria-hidden="true" />

        <SimilarBooksSection bookId={id} />

        <Separator className="my-16" aria-hidden="true" />

        {/* Reviews Section */}
        <section
          id="reviews"
          className="mx-auto max-w-4xl"
          aria-label="Customer Reviews"
        >
          <ReviewsContainer
            isLoading={reviews.isLoadingFeedbacks}
            reviews={reviews.feedbacks}
            averageRating={book.averageRating || 0}
            totalReviews={book.totalReviews || 0}
            sortBy={reviews.sortBy}
            onSortChange={reviews.handleSortChange}
            isSummarizing={reviews.isSummarizing}
            onSummarize={reviews.handleSummarize}
            showReviewForm={reviews.showReviewForm}
            onToggleReviewForm={reviews.handleToggleReviewForm}
            summary={reviews.summary}
            reviewForm={reviews.reviewForm}
            currentPage={reviews.currentPage}
            totalPages={reviews.totalPages}
            onPageChange={reviews.handlePageChange}
          />
        </section>

        <RemoveItemDialog
          open={basket.showRemoveDialog}
          onOpenChange={basket.handleRemoveDialogOpenChange}
          onConfirm={basket.handleConfirmRemove}
        />
      </div>
    </>
  );
}
