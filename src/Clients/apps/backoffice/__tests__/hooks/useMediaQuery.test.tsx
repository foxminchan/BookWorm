import { act, renderHook } from "@testing-library/react";
import { renderToString } from "react-dom/server";
import { afterEach, describe, expect, it, vi } from "vitest";

import { useMediaQuery } from "@workspace/ui/hooks/useMediaQuery";

type ChangeListener = () => void;

function createMockMatchMedia(initialMatchesByQuery: Record<string, boolean>) {
  const listenersByQuery = new Map<string, Set<ChangeListener>>();
  const stateByQuery = { ...initialMatchesByQuery };

  const matchMediaSpy = vi
    .spyOn(globalThis, "matchMedia")
    .mockImplementation((query: string) => {
      let listeners = listenersByQuery.get(query);
      if (!listeners) {
        listeners = new Set<ChangeListener>();
        listenersByQuery.set(query, listeners);
      }

      return {
        get matches() {
          return stateByQuery[query] ?? false;
        },
        media: query,
        onchange: null,
        addListener: vi.fn(),
        removeListener: vi.fn(),
        addEventListener: vi.fn((_event: string, cb: ChangeListener) => {
          listeners.add(cb);
        }),
        removeEventListener: vi.fn((_event: string, cb: ChangeListener) => {
          listeners.delete(cb);
        }),
        dispatchEvent: vi.fn(),
      } as unknown as MediaQueryList;
    });

  const triggerChange = (query: string, matches: boolean) => {
    stateByQuery[query] = matches;
    const listeners = listenersByQuery.get(query);
    if (listeners) {
      for (const listener of listeners) {
        listener();
      }
    }
  };

  return { matchMediaSpy, listenersByQuery, triggerChange };
}

describe("useMediaQuery", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("returns initial match state for a media query", () => {
    createMockMatchMedia({ "(max-width: 1023px)": true });

    const { result } = renderHook(() => useMediaQuery("(max-width: 1023px)"));

    expect(result.current).toBe(true);
  });

  it("updates when media query change events fire", () => {
    const { triggerChange } = createMockMatchMedia({
      "(max-width: 1023px)": false,
    });

    const { result } = renderHook(() => useMediaQuery("(max-width: 1023px)"));
    expect(result.current).toBe(false);

    act(() => {
      triggerChange("(max-width: 1023px)", true);
    });
    expect(result.current).toBe(true);

    act(() => {
      triggerChange("(max-width: 1023px)", false);
    });
    expect(result.current).toBe(false);
  });

  it("re-subscribes cleanly when query changes and cleans up on unmount", () => {
    const { listenersByQuery, triggerChange } = createMockMatchMedia({
      "(min-width: 768px)": false,
      "(min-width: 1024px)": true,
    });

    const { result, rerender, unmount } = renderHook(
      ({ query }: { query: string }) => useMediaQuery(query),
      { initialProps: { query: "(min-width: 768px)" } },
    );

    expect(result.current).toBe(false);
    expect(listenersByQuery.get("(min-width: 768px)")?.size).toBe(1);

    rerender({ query: "(min-width: 1024px)" });

    expect(result.current).toBe(true);
    expect(listenersByQuery.get("(min-width: 768px)")?.size).toBe(0);
    expect(listenersByQuery.get("(min-width: 1024px)")?.size).toBe(1);

    act(() => {
      triggerChange("(min-width: 1024px)", false);
    });
    expect(result.current).toBe(false);

    unmount();
    expect(listenersByQuery.get("(min-width: 1024px)")?.size).toBe(0);
  });

  it("returns serverFallback during SSR", () => {
    createMockMatchMedia({ "(max-width: 1023px)": true });

    function TestComponent({ fallback }: { fallback?: boolean }) {
      const matches = useMediaQuery("(max-width: 1023px)", fallback);
      return <span data-testid="value">{String(matches)}</span>;
    }

    const defaultHtml = renderToString(<TestComponent />);
    expect(defaultHtml).toContain("false");

    const customHtml = renderToString(<TestComponent fallback={true} />);
    expect(customHtml).toContain("true");
  });
});
