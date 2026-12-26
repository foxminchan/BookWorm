import { type ChangeEvent, useState } from "react";

import useBasket from "@workspace/api-hooks/basket/useBasket";
import useCreateBasket from "@workspace/api-hooks/basket/useCreateBasket";
import useDeleteBasket from "@workspace/api-hooks/basket/useDeleteBasket";
import useUpdateBasket from "@workspace/api-hooks/basket/useUpdateBasket";
import { toast } from "@workspace/ui/components/sonner";
import { useDebounceCallback } from "@workspace/ui/hooks/useDebounceCallback";

export function useBookBasket(bookId: string) {
  const [showRemoveDialog, setShowRemoveDialog] = useState(false);

  const { data: basket, refetch: refetchBasket } = useBasket();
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

  const basketItem = basket?.items?.find((item) => item.id === bookId);
  const quantity = basketItem?.quantity ?? 0;

  const mergeBasketItems = (targetQuantity: number) => {
    const existing = basket?.items ?? [];
    const hasItem = existing.some((item) => item.id === bookId);
    return hasItem
      ? existing.map((item) =>
          item.id === bookId
            ? { id: item.id, quantity: targetQuantity }
            : { id: item.id, quantity: item.quantity },
        )
      : [
          ...existing.map((item) => ({ id: item.id, quantity: item.quantity })),
          { id: bookId, quantity: targetQuantity },
        ];
  };

  const handleQuantityDecreaseDebounced = useDebounceCallback(
    () => {
      if (quantity === 1) {
        setShowRemoveDialog(true);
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
        items: [{ id: bookId, quantity: 1 }],
      });
    }
  };

  const handleQuantityChange = (e: ChangeEvent<HTMLInputElement>) => {
    const value = e.target.value;

    if (value === "") {
      setShowRemoveDialog(true);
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
      setShowRemoveDialog(true);
    }
  };

  const handleConfirmRemove = () => {
    const remainingItems =
      basket?.items?.filter((item) => item.id !== bookId) ?? [];

    if (remainingItems.length === 0) {
      deleteBasketMutation.mutate(undefined);
    } else {
      updateBasketMutation.mutate({
        request: {
          items: remainingItems.map((item) => ({
            id: item.id,
            quantity: item.quantity,
          })),
        },
      });
    }
    setShowRemoveDialog(false);
  };

  const handleRemoveDialogOpenChange = (open: boolean) => {
    if (!open) {
      setShowRemoveDialog(false);
    }
  };

  return {
    quantity,
    isAddingToBasket:
      createBasketMutation.isPending || updateBasketMutation.isPending,
    showRemoveDialog,
    handleAddToBasket,
    handleQuantityChange,
    handleQuantityDecreaseDebounced,
    handleQuantityIncreaseDebounced,
    handleConfirmRemove,
    handleRemoveDialogOpenChange,
  };
}
