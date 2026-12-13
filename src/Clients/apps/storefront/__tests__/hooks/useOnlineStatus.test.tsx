import { act, renderHook } from "@testing-library/react";
import { renderToString } from "react-dom/server";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { useOnlineStatus } from "@workspace/ui/hooks/useOnlineStatus";

function setNavigatorOnline(value: boolean) {
  Object.defineProperty(globalThis.navigator, "onLine", {
    value,
    configurable: true,
  });
}

describe("useOnlineStatus", () => {
  beforeEach(() => {
    setNavigatorOnline(true);
  });

  afterEach(() => {
    setNavigatorOnline(true);
    vi.restoreAllMocks();
  });

  it("returns initial navigator.onLine status", () => {
    setNavigatorOnline(false);
    const { result } = renderHook(() => useOnlineStatus());

    expect(result.current).toBe(false);
  });

  it("updates on online and offline events", () => {
    setNavigatorOnline(true);
    const { result } = renderHook(() => useOnlineStatus());

    expect(result.current).toBe(true);

    act(() => {
      setNavigatorOnline(false);
      globalThis.dispatchEvent(new Event("offline"));
    });
    expect(result.current).toBe(false);

    act(() => {
      setNavigatorOnline(true);
      globalThis.dispatchEvent(new Event("online"));
    });
    expect(result.current).toBe(true);
  });

  it("cleans up event listeners on unmount", () => {
    const addSpy = vi.spyOn(globalThis, "addEventListener");
    const removeSpy = vi.spyOn(globalThis, "removeEventListener");

    const { unmount } = renderHook(() => useOnlineStatus());

    expect(addSpy).toHaveBeenCalledWith("online", expect.any(Function));
    expect(addSpy).toHaveBeenCalledWith("offline", expect.any(Function));

    unmount();

    expect(removeSpy).toHaveBeenCalledWith("online", expect.any(Function));
    expect(removeSpy).toHaveBeenCalledWith("offline", expect.any(Function));
  });

  it("returns serverFallback during SSR", () => {
    setNavigatorOnline(false);

    function TestComponent({ fallback }: { fallback?: boolean }) {
      const isOnline = useOnlineStatus(fallback);
      return <span>{String(isOnline)}</span>;
    }

    const defaultHtml = renderToString(<TestComponent />);
    expect(defaultHtml).toContain("true");

    const customHtml = renderToString(<TestComponent fallback={false} />);
    expect(customHtml).toContain("false");
  });
});
