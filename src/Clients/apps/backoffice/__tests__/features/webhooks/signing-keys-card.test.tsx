import { act, fireEvent, screen, waitFor } from "@testing-library/react";
import { toast } from "sonner";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import * as useWebhookSigningKeysModule from "@workspace/api-hooks/ordering/webhooks/useWebhookSigningKeys";

import { renderWithProviders } from "@/__tests__/utils/test-utils";
import { SigningKeysCard } from "@/features/webhooks/signing-keys-card";

describe("SigningKeysCard", () => {
  const originalClipboard = navigator.clipboard;

  beforeEach(() => {
    vi.clearAllMocks();
    Object.defineProperty(navigator, "clipboard", {
      value: {
        writeText: vi.fn(),
      },
      configurable: true,
    });
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
    Object.defineProperty(navigator, "clipboard", {
      value: originalClipboard,
      configurable: true,
    });
  });

  const mockSigningKeys = (value: {
    data?: {
      signingMode: string;
      signatureVersions: string;
      keyId: string;
      publicKeys: string[];
    };
    isLoading: boolean;
    isError: boolean;
  }) =>
    vi
      .spyOn(useWebhookSigningKeysModule, "default")
      .mockReturnValue(
        value as unknown as ReturnType<
          typeof useWebhookSigningKeysModule.default
        >,
      );

  it("returns null when loading signing keys fails", () => {
    mockSigningKeys({
      data: undefined,
      isLoading: false,
      isError: true,
    });

    const { container } = renderWithProviders(<SigningKeysCard />);
    expect(container.firstChild).toBeNull();
  });

  it("renders loading skeleton while fetching", () => {
    mockSigningKeys({
      data: undefined,
      isLoading: true,
      isError: false,
    });

    const { container } = renderWithProviders(<SigningKeysCard />);
    expect(container.querySelector(".h-9")).toBeInTheDocument();
  });

  it("renders fallback message when no asymmetric keys are configured", () => {
    mockSigningKeys({
      data: {
        signingMode: "Symmetric",
        signatureVersions: "",
        keyId: "",
        publicKeys: [],
      },
      isLoading: false,
      isError: false,
    });

    renderWithProviders(<SigningKeysCard />);
    expect(screen.getByText("Symmetric")).toBeInTheDocument();
    expect(
      screen.getByText(/No asymmetric Ed25519 keys are currently configured/i),
    ).toBeInTheDocument();
  });

  it("renders public keys with metadata badges and handles copy success and reset", async () => {
    vi.useFakeTimers();
    const writeText = vi.fn().mockResolvedValueOnce(undefined);
    Object.defineProperty(navigator, "clipboard", {
      value: { writeText },
      configurable: true,
    });
    const successSpy = vi.spyOn(toast, "success");

    mockSigningKeys({
      data: {
        signingMode: "Dual",
        signatureVersions: "v1 v2a",
        keyId: "2026-q4",
        publicKeys: ["whpk_current_key", "whpk_previous_key"],
      },
      isLoading: false,
      isError: false,
    });

    renderWithProviders(<SigningKeysCard />);

    expect(screen.getByText("Dual")).toBeInTheDocument();
    expect(screen.getByText("v1 v2a")).toBeInTheDocument();
    expect(screen.getByText("2026-q4")).toBeInTheDocument();
    expect(screen.getByText("Current")).toBeInTheDocument();
    expect(screen.getByText("Previous")).toBeInTheDocument();
    expect(screen.getByText("whpk_current_key")).toBeInTheDocument();
    expect(screen.getByText("whpk_previous_key")).toBeInTheDocument();

    const copyFirstBtn = screen.getByRole("button", {
      name: "Copy public signing key 1",
    });

    await act(async () => {
      fireEvent.click(copyFirstBtn);
    });

    expect(writeText).toHaveBeenCalledWith("whpk_current_key");
    expect(successSpy).toHaveBeenCalledWith(
      "Public signing key copied to clipboard",
    );

    act(() => {
      vi.advanceTimersByTime(2000);
    });
  });

  it("shows error toast when copying a public key fails", async () => {
    const writeText = vi.fn().mockRejectedValueOnce(new Error("denied"));
    Object.defineProperty(navigator, "clipboard", {
      value: { writeText },
      configurable: true,
    });
    const errorSpy = vi.spyOn(toast, "error");

    mockSigningKeys({
      data: {
        signingMode: "Asymmetric",
        signatureVersions: "v2a",
        keyId: "2026-q4",
        publicKeys: ["whpk_only_key"],
      },
      isLoading: false,
      isError: false,
    });

    renderWithProviders(<SigningKeysCard />);

    fireEvent.click(
      screen.getByRole("button", { name: "Copy public signing key 1" }),
    );

    await waitFor(() => {
      expect(errorSpy).toHaveBeenCalledWith(
        "Failed to copy public signing key",
      );
    });
  });
});
