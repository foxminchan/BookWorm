import useStockAlertStatus from "@workspace/api-hooks/catalog/books/useStockAlertStatus";
import useSubscribeStockAlert from "@workspace/api-hooks/catalog/books/useSubscribeStockAlert";
import useUnsubscribeStockAlert from "@workspace/api-hooks/catalog/books/useUnsubscribeStockAlert";
import { useSession } from "@workspace/storefront-shell/auth-client";
import { toast } from "@workspace/ui/components/sonner";

export function useBookStockAlert(bookId: string, isOutOfStock: boolean) {
  const { data: session } = useSession();
  const { data: status } = useStockAlertStatus(bookId, {
    enabled: Boolean(session?.user) && isOutOfStock,
  });

  const subscribeMutation = useSubscribeStockAlert({
    onSuccess: () => {
      toast.success("We'll email you when this book is back in stock");
    },
    onError: () => {
      toast.error("Failed to subscribe to stock alert");
    },
  });

  const unsubscribeMutation = useUnsubscribeStockAlert({
    onSuccess: () => {
      toast.success("Stock alert removed");
    },
    onError: () => {
      toast.error("Failed to remove stock alert");
    },
  });

  const isStockAlertSubscribed = Boolean(status?.isSubscribed);

  const handleToggleStockAlert = () => {
    if (isStockAlertSubscribed) {
      unsubscribeMutation.mutate(bookId);
    } else {
      subscribeMutation.mutate(bookId);
    }
  };

  return {
    isStockAlertSubscribed,
    isTogglingStockAlert:
      subscribeMutation.isPending || unsubscribeMutation.isPending,
    handleToggleStockAlert,
  };
}
