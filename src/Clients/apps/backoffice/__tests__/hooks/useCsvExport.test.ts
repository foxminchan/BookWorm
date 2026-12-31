import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { useCsvExport } from "@/hooks/useCsvExport";

const mockGet = vi.hoisted(() => vi.fn());
const mockGetProblemDetailsMessage = vi.hoisted(() => vi.fn());
const mockToastError = vi.hoisted(() => vi.fn());

vi.mock("@workspace/api-client/client", () => ({
  apiClient: {
    getKyInstance: () => ({
      get: mockGet,
    }),
  },
  getProblemDetailsMessage: mockGetProblemDetailsMessage,
}));

vi.mock("@workspace/ui/components/sonner", () => ({
  toast: {
    error: mockToastError,
  },
}));

describe("useCsvExport", () => {
  const originalCreateObjectURL = URL.createObjectURL;
  const originalRevokeObjectURL = URL.revokeObjectURL;

  beforeEach(() => {
    vi.clearAllMocks();
    vi.useFakeTimers();
    URL.createObjectURL = vi.fn(() => "blob:http://localhost/mock-csv");
    URL.revokeObjectURL = vi.fn();
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
    URL.createObjectURL = originalCreateObjectURL;
    URL.revokeObjectURL = originalRevokeObjectURL;
  });

  it("streams CSV with searchParams and triggers download", async () => {
    const mockBlob = new Blob(["id,title\n1,Book"], { type: "text/csv" });
    mockGet.mockResolvedValueOnce({
      blob: () => Promise.resolve(mockBlob),
    });

    const clickSpy = vi
      .spyOn(HTMLAnchorElement.prototype, "click")
      .mockImplementation(() => {});

    const { result } = renderHook(() =>
      useCsvExport({
        endpoint: "api/v1/books/export",
        fileName: "books-export.csv",
      }),
    );

    const searchParams = new URLSearchParams({ search: "clean" });

    await act(async () => {
      await result.current.exportCsv(searchParams);
    });

    expect(mockGet).toHaveBeenCalledWith("api/v1/books/export", {
      searchParams,
      headers: {
        Accept: "text/csv, application/problem+json",
      },
      retry: 0,
    });
    expect(URL.createObjectURL).toHaveBeenCalledWith(mockBlob);
    expect(clickSpy).toHaveBeenCalledTimes(1);
    expect(result.current.isExporting).toBe(false);

    vi.advanceTimersByTime(1_000);
    expect(URL.revokeObjectURL).toHaveBeenCalledWith(
      "blob:http://localhost/mock-csv",
    );
  });

  it("passes undefined searchParams when none or empty", async () => {
    mockGet.mockResolvedValueOnce({
      blob: () => Promise.resolve(new Blob(["id\n1"], { type: "text/csv" })),
    });
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(() => {});

    const { result } = renderHook(() =>
      useCsvExport({
        endpoint: "api/v1/orders/export",
        fileName: "orders-export.csv",
      }),
    );

    await act(async () => {
      await result.current.exportCsv(new URLSearchParams());
    });

    expect(mockGet).toHaveBeenCalledWith("api/v1/orders/export", {
      searchParams: undefined,
      headers: {
        Accept: "text/csv, application/problem+json",
      },
      retry: 0,
    });
  });

  it("ignores duplicate calls while an export is already in flight", async () => {
    let resolveRequest!: (value: { blob: () => Promise<Blob> }) => void;
    mockGet.mockImplementationOnce(
      () =>
        new Promise((resolve) => {
          resolveRequest = resolve;
        }),
    );
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(() => {});

    const { result } = renderHook(() =>
      useCsvExport({
        endpoint: "api/v1/books/export",
        fileName: "books-export.csv",
      }),
    );

    let firstPromise!: Promise<void>;
    act(() => {
      firstPromise = result.current.exportCsv();
    });

    expect(result.current.isExporting).toBe(true);

    await act(async () => {
      await result.current.exportCsv();
    });

    expect(mockGet).toHaveBeenCalledTimes(1);

    await act(async () => {
      resolveRequest({
        blob: () => Promise.resolve(new Blob(["ok"], { type: "text/csv" })),
      });
      await firstPromise;
    });

    expect(result.current.isExporting).toBe(false);
  });

  it("shows problem details toast error when export fails", async () => {
    const error = new Error("Network failure");
    mockGet.mockRejectedValueOnce(error);
    mockGetProblemDetailsMessage.mockResolvedValueOnce(
      "Too many rows requested",
    );

    const { result } = renderHook(() =>
      useCsvExport({
        endpoint: "api/v1/orders/export",
        fileName: "orders-export.csv",
      }),
    );

    await act(async () => {
      await result.current.exportCsv();
    });

    expect(mockGetProblemDetailsMessage).toHaveBeenCalledWith(
      error,
      "Failed to export orders-export.csv",
    );
    expect(mockToastError).toHaveBeenCalledWith("Too many rows requested");
    expect(result.current.isExporting).toBe(false);
  });
});
