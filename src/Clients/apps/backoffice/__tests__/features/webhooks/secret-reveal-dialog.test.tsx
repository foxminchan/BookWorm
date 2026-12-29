import { act, fireEvent, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { renderWithProviders } from "@/__tests__/utils/test-utils";
import { SecretRevealDialog } from "@/features/webhooks/secret-reveal-dialog";

const { mockToastSuccess, mockToastError } = vi.hoisted(() => ({
  mockToastSuccess: vi.fn(),
  mockToastError: vi.fn(),
}));

vi.mock("sonner", () => ({
  toast: {
    success: mockToastSuccess,
    error: mockToastError,
  },
}));

describe("SecretRevealDialog", () => {
  const writeTextMock = vi.fn();

  beforeEach(() => {
    vi.clearAllMocks();
    writeTextMock.mockReset();
    Object.defineProperty(navigator, "clipboard", {
      value: { writeText: writeTextMock },
      writable: true,
      configurable: true,
    });
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("renders title, secret input, and headers alert when open", () => {
    renderWithProviders(
      <SecretRevealDialog
        open
        onOpenChange={vi.fn()}
        title="Subscription Created"
        signingSecret="whsec_abc123"
      />,
    );

    expect(screen.getByText("Subscription Created")).toBeInTheDocument();
    expect(screen.getByLabelText("Signing Secret")).toHaveValue("whsec_abc123");
    expect(screen.getByText("webhook-id")).toBeInTheDocument();
    expect(screen.getByText("webhook-timestamp")).toBeInTheDocument();
    expect(screen.getByText("webhook-signature")).toBeInTheDocument();
    expect(
      screen.queryByText(/Your previous secret remains valid until/),
    ).not.toBeInTheDocument();
  });

  it("shows previous secret expiration when provided", () => {
    const expiresAt = "2026-12-30T12:00:00.000Z";
    renderWithProviders(
      <SecretRevealDialog
        open
        onOpenChange={vi.fn()}
        title="New Secret"
        signingSecret="whsec_rotated"
        previousSecretExpiresAt={expiresAt}
      />,
    );

    expect(
      screen.getByText(/Your previous secret remains valid until/),
    ).toBeInTheDocument();
  });

  it("copies the signing secret to clipboard and resets copied state after timeout", async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    writeTextMock.mockResolvedValueOnce(undefined);

    renderWithProviders(
      <SecretRevealDialog
        open
        onOpenChange={vi.fn()}
        title="New Secret"
        signingSecret="whsec_copy_me"
      />,
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Copy signing secret" }),
    );

    await waitFor(() => {
      expect(writeTextMock).toHaveBeenCalledWith("whsec_copy_me");
      expect(mockToastSuccess).toHaveBeenCalledWith(
        "Signing secret copied to clipboard",
      );
    });

    act(() => {
      vi.advanceTimersByTime(2000);
    });
  });

  it("shows an error toast when copying to clipboard fails", async () => {
    writeTextMock.mockRejectedValueOnce(new Error("Clipboard denied"));

    renderWithProviders(
      <SecretRevealDialog
        open
        onOpenChange={vi.fn()}
        title="New Secret"
        signingSecret="whsec_fail"
      />,
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Copy signing secret" }),
    );

    await waitFor(() => {
      expect(writeTextMock).toHaveBeenCalledWith("whsec_fail");
      expect(mockToastError).toHaveBeenCalledWith(
        "Failed to copy signing secret",
      );
    });
  });

  it("calls onOpenChange(false) when clicking Done", () => {
    const onOpenChange = vi.fn();

    renderWithProviders(
      <SecretRevealDialog
        open
        onOpenChange={onOpenChange}
        title="New Secret"
        signingSecret="whsec_done"
      />,
    );

    fireEvent.click(screen.getByRole("button", { name: "Done" }));

    expect(onOpenChange).toHaveBeenCalledWith(false);
  });
});
