import useAddToWishlist from "@workspace/api-hooks/basket/useAddToWishlist";
import useRemoveFromWishlist from "@workspace/api-hooks/basket/useRemoveFromWishlist";
import useWishlist from "@workspace/api-hooks/basket/useWishlist";
import { useSession } from "@workspace/storefront-shell/auth-client";
import { toast } from "@workspace/ui/components/sonner";

export function useBookWishlist(bookId: string) {
  const { data: session } = useSession();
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

  const isInWishlist = Boolean(
    wishlist?.items?.some(
      (item) => item.id.toLowerCase() === bookId.toLowerCase(),
    ),
  );

  const handleToggleWishlist = () => {
    if (isInWishlist) {
      removeFromWishlistMutation.mutate(bookId);
    } else {
      addToWishlistMutation.mutate(bookId);
    }
  };

  return {
    isInWishlist,
    isTogglingWishlist:
      addToWishlistMutation.isPending || removeFromWishlistMutation.isPending,
    handleToggleWishlist,
  };
}
