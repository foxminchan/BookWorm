import { useMemo, useState } from "react";

import { useRouter } from "next/navigation";

import { useAtomValue } from "jotai";

import { getProblemDetailsMessage } from "@workspace/api-client/client";
import useBasket from "@workspace/api-hooks/basket/useBasket";
import useDeleteBasket from "@workspace/api-hooks/basket/useDeleteBasket";
import useUpdateBasket from "@workspace/api-hooks/basket/useUpdateBasket";
import useCreateOrder from "@workspace/api-hooks/ordering/orders/useCreateOrder";
import {
  basketAtom,
  basketItemsAtom,
} from "@workspace/storefront-shell/atoms/basket-atom";
import { DEFAULT_SHIPPING_COST } from "@workspace/storefront-shell/config/app-config";
import type { BasketItem } from "@workspace/types/basket";
import { toast } from "@workspace/ui/components/sonner";

function getDisplayQuantity(
  item: BasketItem,
  modifiedItems: Record<string, number>,
): number {
  return item.quantity + (modifiedItems[item.id] || 0);
}

export function useBasketPage() {
  useBasket();
  const { isPending: isLoadingBasket, data: basket } = useAtomValue(basketAtom);
  const items = useAtomValue(basketItemsAtom);
  const [modifiedItems, setModifiedItems] = useState<Record<string, number>>(
    {},
  );
  const [showRemoveDialog, setShowRemoveDialog] = useState(false);
  const [itemsToRemove, setItemsToRemove] = useState<BasketItem[]>([]);
  const [checkoutError, setCheckoutError] = useState<string | null>(null);
  const router = useRouter();
  const updateBasket = useUpdateBasket();
  const deleteBasket = useDeleteBasket();
  const createOrder = useCreateOrder();

  const updateQuantity = (id: string, delta: number) => {
    const item = items.find((i: BasketItem) => i.id === id);
    if (!item) return;

    const newQuantity = getDisplayQuantity(item, modifiedItems) + delta;
    if (newQuantity < 0) return;

    const diff = newQuantity - item.quantity;

    setModifiedItems((prev) => {
      const next = { ...prev };
      if (diff === 0) {
        delete next[id];
      } else {
        next[id] = diff;
      }
      return next;
    });
  };

  const applyChanges = (filterZeroQuantity: boolean) => {
    const updatedItems = items
      .filter(
        (item) =>
          !filterZeroQuantity || getDisplayQuantity(item, modifiedItems) > 0,
      )
      .map((item) => ({
        id: item.id,
        quantity: getDisplayQuantity(item, modifiedItems),
      }));

    if (updatedItems.length === 0) {
      deleteBasket.mutate(undefined, {
        onSuccess: () => {
          setModifiedItems({});
          setShowRemoveDialog(false);
          setItemsToRemove([]);
          toast.success("Basket updated");
        },
        onError: () => {
          toast.error("Failed to update basket");
        },
      });
      return;
    }

    updateBasket.mutate(
      { request: { items: updatedItems } },
      {
        onSuccess: () => {
          setModifiedItems({});
          setShowRemoveDialog(false);
          setItemsToRemove([]);
          toast.success("Basket updated");
        },
        onError: () => {
          toast.error("Failed to update basket");
        },
      },
    );
  };

  const saveAllQuantities = () => {
    const zeroItems = items.filter(
      (item) => getDisplayQuantity(item, modifiedItems) <= 0,
    );

    if (zeroItems.length > 0) {
      setItemsToRemove(zeroItems);
      setShowRemoveDialog(true);
    } else {
      applyChanges(false);
    }
  };

  const removeItem = (id: string) => {
    const updatedItems = items
      .filter((item) => item.id !== id)
      .map((item) => ({
        id: item.id,
        quantity: item.quantity,
      }));

    if (updatedItems.length === 0) {
      deleteBasket.mutate(undefined, {
        onSuccess: () => {
          setModifiedItems({});
          toast.success("Item removed from basket");
        },
        onError: () => {
          toast.error("Failed to remove item");
        },
      });
      return;
    }

    updateBasket.mutate(
      { request: { items: updatedItems } },
      {
        onSuccess: () => {
          setModifiedItems((prev) => {
            const next = { ...prev };
            delete next[id];
            return next;
          });
          toast.success("Item removed from basket");
        },
        onError: () => {
          toast.error("Failed to remove item");
        },
      },
    );
  };

  const clearBasket = () => {
    deleteBasket.mutate(undefined, {
      onSuccess: () => {
        setModifiedItems({});
        toast.success("Basket cleared");
      },
      onError: () => {
        toast.error("Failed to clear basket");
      },
    });
  };

  const subtotal = useMemo(
    () =>
      items.reduce((acc, item) => {
        const displayQty = getDisplayQuantity(item, modifiedItems);
        return acc + (item.priceSale ?? item.price) * displayQty;
      }, 0),
    [items, modifiedItems],
  );
  const total = subtotal + DEFAULT_SHIPPING_COST;

  const hasChanges = useMemo(
    () => Object.values(modifiedItems).some((diff) => diff !== 0),
    [modifiedItems],
  );

  const handleCheckout = () => {
    if (!basket?.id) return;

    setCheckoutError(null);
    createOrder.mutate(basket.id, {
      onSuccess: (orderId) => {
        router.push(`/checkout/confirmation?orderId=${orderId}`);
      },
      onError: (error) => {
        void getProblemDetailsMessage(
          error,
          "Unable to place your order. Please try again.",
        ).then((message) => {
          setCheckoutError(message);
        });
      },
    });
  };

  return {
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
    isCheckingOut: createOrder.isPending,
    updateQuantity,
    applyChanges,
    saveAllQuantities,
    removeItem,
    clearBasket,
    handleCheckout,
  };
}
