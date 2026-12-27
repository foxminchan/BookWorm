import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import * as useStockAlertStatusModule from "@workspace/api-hooks/catalog/books/useStockAlertStatus";
import * as useSubscribeStockAlertModule from "@workspace/api-hooks/catalog/books/useSubscribeStockAlert";
import * as useUnsubscribeStockAlertModule from "@workspace/api-hooks/catalog/books/useUnsubscribeStockAlert";
import * as authClient from "@workspace/storefront-shell/auth-client";
import { toast } from "@workspace/ui/components/sonner";

import { useBookStockAlert } from "@/features/catalog/product/hooks/use-book-stock-alert";

describe("useBookStockAlert", () => {
  const subscribeMutate = vi.fn();
  const unsubscribeMutate = vi.fn();

  let useSessionSpy: ReturnType<typeof vi.spyOn>;
  let useStockAlertStatusSpy: ReturnType<typeof vi.spyOn>;
  let useSubscribeStockAlertSpy: ReturnType<typeof vi.spyOn>;
  let useUnsubscribeStockAlertSpy: ReturnType<typeof vi.spyOn>;
  let toastSuccessSpy: ReturnType<typeof vi.spyOn>;
  let toastErrorSpy: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    vi.clearAllMocks();
    useSessionSpy = vi.spyOn(authClient, "useSession").mockReturnValue({
      data: { user: { id: "user-1", name: "Test User" } },
    } as ReturnType<typeof authClient.useSession>);
    useStockAlertStatusSpy = vi
      .spyOn(useStockAlertStatusModule, "default")
      .mockReturnValue({
        data: { isSubscribed: false },
      } as ReturnType<typeof useStockAlertStatusModule.default>);
    useSubscribeStockAlertSpy = vi
      .spyOn(useSubscribeStockAlertModule, "default")
      .mockReturnValue({
        mutate: subscribeMutate,
        isPending: false,
      } as unknown as ReturnType<typeof useSubscribeStockAlertModule.default>);
    useUnsubscribeStockAlertSpy = vi
      .spyOn(useUnsubscribeStockAlertModule, "default")
      .mockReturnValue({
        mutate: unsubscribeMutate,
        isPending: false,
      } as unknown as ReturnType<
        typeof useUnsubscribeStockAlertModule.default
      >);
    toastSuccessSpy = vi.spyOn(toast, "success").mockImplementation(() => "");
    toastErrorSpy = vi.spyOn(toast, "error").mockImplementation(() => "");
  });

  afterEach(() => {
    useSessionSpy.mockRestore();
    useStockAlertStatusSpy.mockRestore();
    useSubscribeStockAlertSpy.mockRestore();
    useUnsubscribeStockAlertSpy.mockRestore();
    toastSuccessSpy.mockRestore();
    toastErrorSpy.mockRestore();
  });

  it("enables status query only when authenticated and out of stock", () => {
    renderHook(() => useBookStockAlert("book-1", true));
    expect(useStockAlertStatusSpy).toHaveBeenCalledWith("book-1", {
      enabled: true,
    });

    useSessionSpy.mockReturnValue({ data: null } as ReturnType<
      typeof authClient.useSession
    >);
    renderHook(() => useBookStockAlert("book-1", true));
    expect(useStockAlertStatusSpy).toHaveBeenLastCalledWith("book-1", {
      enabled: false,
    });
  });

  it("subscribes when not subscribed and unsubscribes when subscribed", () => {
    const { result } = renderHook(() => useBookStockAlert("book-1", true));
    expect(result.current.isStockAlertSubscribed).toBe(false);

    act(() => {
      result.current.handleToggleStockAlert();
    });
    expect(subscribeMutate).toHaveBeenCalledWith("book-1");

    useStockAlertStatusSpy.mockReturnValue({
      data: { isSubscribed: true },
    } as ReturnType<typeof useStockAlertStatusModule.default>);
    const subscribedHook = renderHook(() => useBookStockAlert("book-1", true));
    expect(subscribedHook.result.current.isStockAlertSubscribed).toBe(true);

    act(() => {
      subscribedHook.result.current.handleToggleStockAlert();
    });
    expect(unsubscribeMutate).toHaveBeenCalledWith("book-1");
  });

  it("shows toast notifications for subscribe and unsubscribe callbacks", () => {
    renderHook(() => useBookStockAlert("book-1", true));

    const subscribeOptions = useSubscribeStockAlertSpy.mock.calls[0]?.[0] as {
      onSuccess: () => void;
      onError: () => void;
    };
    const unsubscribeOptions = useUnsubscribeStockAlertSpy.mock
      .calls[0]?.[0] as {
      onSuccess: () => void;
      onError: () => void;
    };

    subscribeOptions.onSuccess();
    expect(toastSuccessSpy).toHaveBeenCalledWith(
      "We'll email you when this book is back in stock",
    );

    subscribeOptions.onError();
    expect(toastErrorSpy).toHaveBeenCalledWith(
      "Failed to subscribe to stock alert",
    );

    unsubscribeOptions.onSuccess();
    expect(toastSuccessSpy).toHaveBeenCalledWith("Stock alert removed");

    unsubscribeOptions.onError();
    expect(toastErrorSpy).toHaveBeenCalledWith("Failed to remove stock alert");
  });

  it("reports toggling state while either mutation is pending", () => {
    useSubscribeStockAlertSpy.mockReturnValue({
      mutate: subscribeMutate,
      isPending: true,
    } as unknown as ReturnType<typeof useSubscribeStockAlertModule.default>);
    const { result } = renderHook(() => useBookStockAlert("book-1", true));
    expect(result.current.isTogglingStockAlert).toBe(true);
  });
});
