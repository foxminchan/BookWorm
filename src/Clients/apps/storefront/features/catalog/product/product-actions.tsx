"use client";

import { type ChangeEvent, useState } from "react";

import { useRouter } from "next/navigation";

import { Bell, BellRing, Heart, Loader2, ShoppingBasket } from "lucide-react";

import { useSession } from "@workspace/storefront-shell/auth-client";
import { QuantityControl } from "@workspace/storefront-shell/components/quantity-control";
import { Button } from "@workspace/ui/components/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@workspace/ui/components/dialog";

type ProductActionsProps = {
  quantity: number;
  status: string;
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

export default function ProductActions({
  quantity,
  status,
  isAddingToBasket,
  onAddToBasket,
  onQuantityChange,
  onDecrease,
  onIncrease,
  isInWishlist = false,
  isTogglingWishlist = false,
  onToggleWishlist,
  isStockAlertSubscribed = false,
  isTogglingStockAlert = false,
  onToggleStockAlert,
}: Readonly<ProductActionsProps>) {
  const { data: session } = useSession();
  const router = useRouter();
  const [showLoginDialog, setShowLoginDialog] = useState(false);

  const handleAddToBasket = () => {
    if (!session?.user) {
      setShowLoginDialog(true);
      return;
    }
    onAddToBasket();
  };

  const handleToggleWishlist = () => {
    if (!session?.user) {
      setShowLoginDialog(true);
      return;
    }
    onToggleWishlist?.();
  };

  const handleToggleStockAlert = () => {
    if (!session?.user) {
      setShowLoginDialog(true);
      return;
    }
    onToggleStockAlert?.();
  };

  return (
    <>
      <div className="flex flex-col gap-4 sm:flex-row">
        {quantity === 0 ? (
          <Button
            size="lg"
            className="h-14 w-full gap-3 rounded-full px-10 text-lg shadow-lg shadow-primary/20 sm:w-auto"
            onClick={handleAddToBasket}
            disabled={status !== "InStock" || isAddingToBasket}
          >
            {isAddingToBasket ? (
              <>
                <Loader2 className="size-5 animate-spin" />
                Adding...
              </>
            ) : (
              <>
                <ShoppingBasket className="size-5" /> Add to Basket
              </>
            )}
          </Button>
        ) : (
          <QuantityControl
            quantity={quantity}
            onDecrease={onDecrease}
            onIncrease={onIncrease}
            onQuantityChange={onQuantityChange}
            variant="input"
            size="lg"
          />
        )}

        {status === "OutOfStock" && onToggleStockAlert && (
          <Button
            type="button"
            variant="outline"
            size="lg"
            className="h-14 gap-2 rounded-full px-6"
            onClick={handleToggleStockAlert}
            disabled={isTogglingStockAlert}
            aria-pressed={isStockAlertSubscribed}
            aria-label={
              isStockAlertSubscribed
                ? "Remove back-in-stock alert"
                : "Notify me when back in stock"
            }
          >
            {isStockAlertSubscribed ? (
              <BellRing className="size-5 text-primary" aria-hidden="true" />
            ) : (
              <Bell className="size-5" aria-hidden="true" />
            )}
            <span>{isStockAlertSubscribed ? "Alert Set" : "Notify Me"}</span>
          </Button>
        )}

        {onToggleWishlist && (
          <Button
            type="button"
            variant="outline"
            size="lg"
            className="h-14 gap-2 rounded-full px-6"
            onClick={handleToggleWishlist}
            disabled={isTogglingWishlist}
            aria-pressed={isInWishlist}
            aria-label={
              isInWishlist ? "Remove from wishlist" : "Save to wishlist"
            }
          >
            <Heart
              className={`size-5 ${isInWishlist ? "fill-primary text-primary" : ""}`}
              aria-hidden="true"
            />
            <span>{isInWishlist ? "Saved" : "Save"}</span>
          </Button>
        )}
      </div>

      <Dialog open={showLoginDialog} onOpenChange={setShowLoginDialog}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Login Required</DialogTitle>
            <DialogDescription>
              You need to be logged in to add items to your basket. Please login
              or register to continue shopping.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter className="gap-2 sm:gap-0">
            <Button variant="outline" onClick={() => setShowLoginDialog(false)}>
              Cancel
            </Button>
            <Button onClick={() => router.push("/login")}>Login</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
