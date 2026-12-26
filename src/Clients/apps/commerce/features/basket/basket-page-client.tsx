"use client";

import { AlertCircle, ShoppingBag } from "lucide-react";

import { EmptyState } from "@workspace/storefront-shell/components/empty-state";
import { RemoveItemDialog } from "@workspace/storefront-shell/components/remove-item-dialog";
import { DEFAULT_SHIPPING_COST } from "@workspace/storefront-shell/config/app-config";
import {
  Alert,
  AlertDescription,
  AlertTitle,
} from "@workspace/ui/components/alert";

import BasketLoadingSkeleton from "@/components/loading-skeleton";
import BasketHeader from "@/features/basket/basket-header";
import BasketItemsList from "@/features/basket/basket-items-list";
import BasketSummary from "@/features/basket/basket-summary";
import { useBasketPage } from "@/features/basket/use-basket-page";

export default function BasketPageClient() {
  const {
    isLoadingBasket,
    items,
    modifiedItems,
    showRemoveDialog,
    setShowRemoveDialog,
    itemsToRemove,
    checkoutError,
    subtotal,
    total,
    hasChanges,
    isCheckingOut,
    updateQuantity,
    applyChanges,
    saveAllQuantities,
    removeItem,
    clearBasket,
    handleCheckout,
  } = useBasketPage();

  if (isLoadingBasket) {
    return (
      <main className="container mx-auto grow px-4 py-12">
        <BasketLoadingSkeleton />
      </main>
    );
  }

  return (
    <>
      <main className="container mx-auto grow px-4 py-12">
        <BasketHeader
          hasChanges={hasChanges}
          hasItems={items.length > 0}
          onSaveChanges={saveAllQuantities}
          onClearBasket={clearBasket}
        />

        {checkoutError && (
          <Alert variant="destructive" className="mb-6">
            <AlertCircle className="h-4 w-4" />
            <AlertTitle>Checkout Failed</AlertTitle>
            <AlertDescription>{checkoutError}</AlertDescription>
          </Alert>
        )}

        {items.length > 0 ? (
          <div className="mx-auto grid max-w-5xl grid-cols-1 gap-12 lg:grid-cols-12">
            <BasketItemsList
              items={items}
              modifiedItems={modifiedItems}
              onUpdateQuantity={updateQuantity}
              onRemoveItem={removeItem}
            />
            <BasketSummary
              subtotal={subtotal}
              shipping={DEFAULT_SHIPPING_COST}
              total={total}
              isCheckingOut={isCheckingOut}
              onCheckout={handleCheckout}
            />
          </div>
        ) : (
          <EmptyState
            icon={ShoppingBag}
            title="Your basket is empty"
            description="Looks like you haven't added any books to your collection yet."
            actionLabel="Explore the Collection"
            actionHref="/shop"
          />
        )}
      </main>
      <RemoveItemDialog
        open={showRemoveDialog}
        onOpenChange={setShowRemoveDialog}
        items={itemsToRemove.map((item) => ({
          id: item.id,
          name: item.name || "Unknown Item",
        }))}
        onConfirm={() => applyChanges(true)}
        title="Remove items with zero quantity?"
        cancelLabel="Keep in Basket"
        confirmLabel="Remove Items"
      />
    </>
  );
}
