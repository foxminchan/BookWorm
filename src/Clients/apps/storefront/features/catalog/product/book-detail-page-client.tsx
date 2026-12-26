"use client";

import { type ChangeEvent, useCallback, useReducer } from "react";

import Link from "next/link";
import { notFound } from "next/navigation";

import { ArrowLeft } from "lucide-react";

import useAddToWishlist from "@workspace/api-hooks/basket/useAddToWishlist";
import useBasket from "@workspace/api-hooks/basket/useBasket";
import useCreateBasket from "@workspace/api-hooks/basket/useCreateBasket";
import useDeleteBasket from "@workspace/api-hooks/basket/useDeleteBasket";
import useRemoveFromWishlist from "@workspace/api-hooks/basket/useRemoveFromWishlist";
import useUpdateBasket from "@workspace/api-hooks/basket/useUpdateBasket";
import useWishlist from "@workspace/api-hooks/basket/useWishlist";
import useBook from "@workspace/api-hooks/catalog/books/useBook";
import useCreateFeedback from "@workspace/api-hooks/rating/useCreateFeedback";
import useFeedbacks from "@workspace/api-hooks/rating/useFeedbacks";
import useSummaryFeedback from "@workspace/api-hooks/rating/useSummaryFeedback";
import { RemoveItemDialog } from "@workspace/storefront-shell/components/remove-item-dialog";
import { Separator } from "@workspace/ui/components/separator";
import { toast } from "@workspace/ui/components/sonner";
import { useDebounceCallback } from "@workspace/ui/hooks/useDebounceCallback";

import { JsonLd } from "@/components/json-ld";
import { ProductLoadingSkeleton } from "@/components/loading-skeleton";
import ProductSection from "@/features/catalog/product/product-section";
import ReviewsContainer from "@/features/catalog/product/reviews-container";
import { useSession } from "@/lib/auth-client";
import { getReviewSortParams } from "@/lib/pattern";
import { generateBreadcrumbJsonLd, generateProductJsonLd } from "@/lib/seo";

import {
  bookDetailReducer,
  initialBookDetailState,
} from "./book-detail-reducer";

const REVIEWS_PER_PAGE = 5;

type BookDetailPageClientProps = {
  id: string;
};

export default function BookDetailPageClient({
  id,
}: Readonly<BookDetailPageClientProps>) {
  const [state, dispatch] = useReducer(
    bookDetailReducer,
    initialBookDetailState,
  );

  // Convert sortBy to API parameters
  const sortParams = getReviewSortParams(state.sortBy);

  // API hooks - these will use the hydrated data from the server
  const { data: book, isLoading: isLoadingBook, isError } = useBook(id);
  const { data: feedbacksData, isLoading: isLoadingFeedbacks } = useFeedbacks({
    bookId: id,
    pageSize: REVIEWS_PER_PAGE,
    pageIndex: state.currentPage,
    orderBy: sortParams.orderBy,
    isDescending: sortParams.isDescending,
  });
  const {
    data: summaryData,
    isLoading: isSummarizing,
    refetch: refetchSummary,
  } = useSummaryFeedback(id, { enabled: false });
  const { data: session } = useSession();
  const { data: basket, refetch: refetchBasket } = useBasket();
  const { data: wishlist } = useWishlist({ enabled: Boolean(session?.user) });
  const addToWishlistMutation = useAddToWishlist({
    onSuccess: () => {
      toast.success("Saved to wishlist");
    },
    onError: () => {
      toast.error("Failed to save to wishlist");
    },
  });
  const removeFromWishlistMutation = useRemoveFromWishlist({
    onSuccess: () => {
      toast.success("Removed from wishlist");
    },
    onError: () => {
      toast.error("Failed to remove from wishlist");
    },
  });
  const createBasketMutation = useCreateBasket({
    onSuccess: () => {
      refetchBasket();
      toast.success("Added to basket");
    },
    onError: () => {
      toast.error("Failed to add to basket");
    },
  });
  const updateBasketMutation = useUpdateBasket({
    onSuccess: () => {
      refetchBasket();
    },
    onError: () => {
      toast.error("Failed to update basket");
    },
  });
  const deleteBasketMutation = useDeleteBasket({
    onSuccess: () => {
      toast.success("Removed from basket");
    },
    onError: () => {
      toast.error("Failed to remove from basket");
    },
  });
  const createFeedbackMutation = useCreateFeedback();
  const basketItem = basket?.items?.find((item) => item.id === id);
  const quantity = basketItem?.quantity ?? 0;
  const isInWishlist = Boolean(
    wishlist?.items?.some((item) => item.id.toLowerCase() === id.toLowerCase()),
  );
  const feedbacks = feedbacksData?.items ?? [];

  const mergeBasketItems = (targetQuantity: number) => {
    const existing = basket?.items ?? [];
    const hasItem = existing.some((item) => item.id === id);
    const merged = hasItem
      ? existing.map((item) =>
          item.id === id
            ? { id: item.id, quantity: targetQuantity }
            : { id: item.id, quantity: item.quantity },
        )
      : [
          ...existing.map((item) => ({ id: item.id, quantity: item.quantity })),
          { id, quantity: targetQuantity },
        ];
    return merged;
  };

  const handleQuantityDecreaseDebounced = useDebounceCallback(
    () => {
      if (quantity === 1) {
        dispatch({ type: "SHOW_REMOVE_DIALOG" });
      } else {
        const newQuantity = Math.max(0, quantity - 1);
        updateBasketMutation.mutate({
          request: {
            items: mergeBasketItems(newQuantity),
          },
        });
      }
    },
    300,
    { leading: true, trailing: false },
  );

  const handleQuantityIncreaseDebounced = useDebounceCallback(
    () => {
      const newQuantity = Math.min(99, quantity + 1);
      updateBasketMutation.mutate({
        request: {
          items: mergeBasketItems(newQuantity),
        },
      });
    },
    300,
    { leading: true, trailing: false },
  );

  const handleSortChange = useCallback(
    (newSort: "newest" | "highest" | "lowest") => {
      dispatch({ type: "SET_SORT", sortBy: newSort });
    },
    [],
  );

  const handlePageChange = useCallback((page: number) => {
    dispatch({ type: "SET_PAGE", page });
  }, []);

  const handleToggleReviewForm = useCallback(() => {
    dispatch({ type: "TOGGLE_REVIEW_FORM" });
  }, []);

  const handleReviewFieldChange = useCallback(
    (field: string, value: string | number) => {
      dispatch({ type: "UPDATE_REVIEW", field, value });
    },
    [],
  );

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

  const handleSummarize = () => {
    refetchSummary();
  };

  const handleSubmitReview = () => {
    createFeedbackMutation.mutate(
      {
        ...state.newReview,
        bookId: id,
      },
      {
        onSuccess: () => {
          dispatch({ type: "RESET_REVIEW" });
          toast.success("Review submitted");
        },
        onError: () => {
          toast.error("Failed to submit review");
        },
      },
    );
  };

  const handleAddToBasket = () => {
    const existingItems = basket?.items ?? [];
    if (existingItems.length > 0) {
      updateBasketMutation.mutate({
        request: {
          items: mergeBasketItems(quantity + 1),
        },
      });
    } else {
      createBasketMutation.mutate({
        items: [{ id: id, quantity: 1 }],
      });
    }
  };

  const handleToggleWishlist = () => {
    if (isInWishlist) {
      removeFromWishlistMutation.mutate(id);
    } else {
      addToWishlistMutation.mutate(id);
    }
  };

  const handleQuantityChange = (e: ChangeEvent<HTMLInputElement>) => {
    const value = e.target.value;

    if (value === "") {
      dispatch({ type: "SHOW_REMOVE_DIALOG" });
      return;
    }

    const numValue = Number.parseInt(value, 10);

    if (!Number.isNaN(numValue) && numValue > 0 && numValue <= 99) {
      updateBasketMutation.mutate({
        request: {
          items: mergeBasketItems(numValue),
        },
      });
    } else if (numValue <= 0) {
      dispatch({ type: "SHOW_REMOVE_DIALOG" });
    }
  };

  const handleConfirmRemove = () => {
    // Filter out the current item from basket
    const remainingItems =
      basket?.items?.filter((item) => item.id !== id) ?? [];

    if (remainingItems.length === 0) {
      // Delete the basket if no items remain
      deleteBasketMutation.mutate(undefined);
    } else {
      // Update basket with remaining items
      updateBasketMutation.mutate({
        request: {
          items: remainingItems.map((item) => ({
            id: item.id,
            quantity: item.quantity,
          })),
        },
      });
    }
    dispatch({ type: "HIDE_REMOVE_DIALOG" });
  };

  const totalCount = feedbacksData?.totalCount ?? 0;
  const totalPages = Math.ceil(totalCount / REVIEWS_PER_PAGE);

  const productJsonLd = generateProductJsonLd(book, feedbacks);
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
          quantity={quantity}
          isAddingToBasket={
            createBasketMutation.isPending || updateBasketMutation.isPending
          }
          onAddToBasket={handleAddToBasket}
          onQuantityChange={handleQuantityChange}
          onDecrease={handleQuantityDecreaseDebounced}
          onIncrease={handleQuantityIncreaseDebounced}
          isInWishlist={isInWishlist}
          isTogglingWishlist={
            addToWishlistMutation.isPending ||
            removeFromWishlistMutation.isPending
          }
          onToggleWishlist={handleToggleWishlist}
        />

        <Separator className="my-16" aria-hidden="true" />

        {/* Reviews Section */}
        <section
          id="reviews"
          className="mx-auto max-w-4xl"
          aria-label="Customer Reviews"
        >
          <ReviewsContainer
            isLoading={isLoadingFeedbacks}
            reviews={feedbacks}
            averageRating={book.averageRating || 0}
            totalReviews={book.totalReviews || 0}
            sortBy={state.sortBy}
            onSortChange={handleSortChange}
            isSummarizing={isSummarizing}
            onSummarize={handleSummarize}
            showReviewForm={state.showReviewForm}
            onToggleReviewForm={handleToggleReviewForm}
            summary={summaryData?.summary}
            reviewForm={{
              firstName: state.newReview.firstName || "",
              lastName: state.newReview.lastName || "",
              comment: state.newReview.comment || "",
              rating: state.newReview.rating,
              isSubmitting: createFeedbackMutation.isPending,
              onChange: handleReviewFieldChange,
              onSubmit: handleSubmitReview,
            }}
            currentPage={state.currentPage}
            totalPages={totalPages}
            onPageChange={handlePageChange}
          />
        </section>

        <RemoveItemDialog
          open={state.showRemoveDialog}
          onOpenChange={(open) =>
            !open && dispatch({ type: "HIDE_REMOVE_DIALOG" })
          }
          onConfirm={handleConfirmRemove}
        />
      </div>
    </>
  );
}
