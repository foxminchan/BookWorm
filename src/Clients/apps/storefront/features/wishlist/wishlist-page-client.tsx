"use client";

import { Heart } from "lucide-react";

import useBasket from "@workspace/api-hooks/basket/useBasket";
import useCreateBasket from "@workspace/api-hooks/basket/useCreateBasket";
import useRemoveFromWishlist from "@workspace/api-hooks/basket/useRemoveFromWishlist";
import useUpdateBasket from "@workspace/api-hooks/basket/useUpdateBasket";
import useWishlist from "@workspace/api-hooks/basket/useWishlist";
import { useSession } from "@workspace/storefront-shell/auth-client";
import { EmptyState } from "@workspace/storefront-shell/components/empty-state";
import { Skeleton } from "@workspace/ui/components/skeleton";
import { toast } from "@workspace/ui/components/sonner";

import { WishlistItemRow } from "./wishlist-item-row";

export default function WishlistPageClient() {
  const { data: session, isPending: isSessionPending } = useSession();
  const isAuthenticated = Boolean(session?.user);

  const {
    data: wishlist,
    isLoading: isLoadingWishlist,
    isError,
  } = useWishlist({ enabled: isAuthenticated });
  const { data: basket, refetch: refetchBasket } = useBasket({
    enabled: isAuthenticated,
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
      toast.success("Added to basket");
    },
    onError: () => {
      toast.error("Failed to add to basket");
    },
  });

  const handleAddToBasket = (bookId: string) => {
    const existing = basket?.items ?? [];
    if (existing.length === 0) {
      createBasketMutation.mutate({ items: [{ id: bookId, quantity: 1 }] });
      return;
    }

    const found = existing.some((item) => item.id === bookId);
    const items = found
      ? existing.map((item) =>
          item.id === bookId
            ? { id: item.id, quantity: Math.min(99, item.quantity + 1) }
            : { id: item.id, quantity: item.quantity },
        )
      : [
          ...existing.map((item) => ({ id: item.id, quantity: item.quantity })),
          { id: bookId, quantity: 1 },
        ];

    updateBasketMutation.mutate({ request: { items } });
  };

  if (isSessionPending || (isAuthenticated && isLoadingWishlist)) {
    return (
      <div className="container mx-auto max-w-4xl px-4 py-10">
        <h1 className="mb-6 text-3xl font-bold tracking-tight">Wishlist</h1>
        <div
          className="space-y-4"
          aria-busy="true"
          aria-label="Loading wishlist"
        >
          <Skeleton className="h-24 w-full" />
          <Skeleton className="h-24 w-full" />
          <Skeleton className="h-24 w-full" />
        </div>
      </div>
    );
  }

  if (!isAuthenticated) {
    return (
      <div className="container mx-auto max-w-4xl px-4 py-10">
        <h1 className="mb-6 text-3xl font-bold tracking-tight">Wishlist</h1>
        <EmptyState
          icon={Heart}
          title="Sign in to view your wishlist"
          description="Save books you want to read later and access them from any device."
          actionLabel="Login"
          actionHref="/login"
        />
      </div>
    );
  }

  if (isError) {
    return (
      <div className="container mx-auto max-w-4xl px-4 py-10">
        <h1 className="mb-6 text-3xl font-bold tracking-tight">Wishlist</h1>
        <EmptyState
          icon={Heart}
          title="Unable to load your wishlist"
          description="Please try again in a moment."
          actionLabel="Browse Books"
          actionHref="/shop"
        />
      </div>
    );
  }

  const items = wishlist?.items ?? [];

  return (
    <div className="container mx-auto max-w-4xl px-4 py-10">
      <div className="mb-8 flex items-baseline justify-between gap-4">
        <h1 className="text-3xl font-bold tracking-tight">Wishlist</h1>
        {items.length > 0 && (
          <p className="text-sm text-muted-foreground">
            {items.length} {items.length === 1 ? "book" : "books"} saved
          </p>
        )}
      </div>

      {items.length === 0 ? (
        <EmptyState
          icon={Heart}
          title="Your wishlist is empty"
          description="Save books from the catalog to keep track of what you want to read next."
          actionLabel="Browse Books"
          actionHref="/shop"
        />
      ) : (
        <ul className="space-y-4" aria-label="Saved books">
          {items.map((item) => (
            <li key={item.id}>
              <WishlistItemRow
                item={item}
                isRemoving={removeFromWishlistMutation.isPending}
                isAddingToBasket={
                  createBasketMutation.isPending ||
                  updateBasketMutation.isPending
                }
                onRemove={(bookId) => removeFromWishlistMutation.mutate(bookId)}
                onAddToBasket={handleAddToBasket}
              />
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
