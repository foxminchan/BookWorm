import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { toast } from "@workspace/ui/components/sonner";

import { useBookStockAlert } from "@/features/catalog/product/hooks/use-book-stock-alert";

const mockUseSession = vi.hoisted(() => vi.fn());
const mockUseStockAlertStatus = vi.hoisted(() => vi.fn());
const mockUseSubscribeStockAlert = vi.hoisted(() => vi.fn());
const mockUseUnsubscribeStockAlert = vi.hoisted(() => vi.fn());

vi.mock("@workspace/storefront-shell/auth-client", () => ({
  useSession: mockUseSession,
}));
vi.mock("@workspace/api-hooks/catalog/books/useStockAlertStatus", () => ({
  default: mockUseStockAlertStatus,
}));
vi.mock("@workspace/api-hooks/catalog/books/useSubscribeStockAlert", () => ({
  default: mockUseSubscribeStockAlert,
}));
vi.mock("@workspace/api-hooks/catalog/books/useUnsubscribeStockAlert", () => ({
  default: mockUseUnsubscribeStockAlert,
}));
vi.mock("@workspace/ui/components/sonner", () => ({
  toast: {
    success: vi.fn(),
    error: vi.fn(),
  },
}));

describe("useBookStockAlert", () => {
  const subscribeMutate = vi.fn();
  const unsubscribeMutate = vi.fn();

  beforeEach(() => {
    vi.clearAllMocks();
    mockUseSession.mockReturnValue({
      data: { user: { id: "user-1", name: "Test User" } },
    });
    mockUseStockAlertStatus.mockReturnValue({
      data: { isSubscribed: false },
    });
    mockUseSubscribeStockAlert.mockReturnValue({
      mutate: subscribeMutate,
      isPending: false,
    });
    mockUseUnsubscribeStockAlert.mockReturnValue({
      mutate: unsubscribeMutate,
      isPending: false,
    });
  });

  it("enables status query only when authenticated and out of stock", () => {
    renderHook(() => useBookStockAlert("book-1", true));
    expect(mockUseStockAlertStatus).toHaveBeenCalledWith("book-1", {
      enabled: true,
    });

    mockUseSession.mockReturnValue({ data: null });
    renderHook(() => useBookStockAlert("book-1", true));
    expect(mockUseStockAlertStatus).toHaveBeenLastCalledWith("book-1", {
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

    mockUseStockAlertStatus.mockReturnValue({
      data: { isSubscribed: true },
    });
    const subscribedHook = renderHook(() => useBookStockAlert("book-1", true));
    expect(subscribedHook.result.current.isStockAlertSubscribed).toBe(true);

    act(() => {
      subscribedHook.result.current.handleToggleStockAlert();
    });
    expect(unsubscribeMutate).toHaveBeenCalledWith("book-1");
  });

  it("shows toast notifications for subscribe and unsubscribe callbacks", () => {
    renderHook(() => useBookStockAlert("book-1", true));

    const subscribeOptions = mockUseSubscribeStockAlert.mock.calls[0]?.[0];
    const unsubscribeOptions = mockUseUnsubscribeStockAlert.mock.calls[0]?.[0];

    subscribeOptions.onSuccess();
    expect(toast.success).toHaveBeenCalledWith(
      "We'll email you when this book is back in stock",
    );

    subscribeOptions.onError();
    expect(toast.error).toHaveBeenCalledWith(
      "Failed to subscribe to stock alert",
    );

    unsubscribeOptions.onSuccess();
    expect(toast.success).toHaveBeenCalledWith("Stock alert removed");

    unsubscribeOptions.onError();
    expect(toast.error).toHaveBeenCalledWith("Failed to remove stock alert");
  });

  it("reports toggling state while either mutation is pending", () => {
    mockUseSubscribeStockAlert.mockReturnValue({
      mutate: subscribeMutate,
      isPending: true,
    });
    const { result } = renderHook(() => useBookStockAlert("book-1", true));
    expect(result.current.isTogglingStockAlert).toBe(true);
  });
});
