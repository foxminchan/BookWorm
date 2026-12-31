import { fireEvent, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import type { WebhookSubscription } from "@workspace/types/ordering/webhooks";

import { renderWithProviders } from "@/__tests__/utils/test-utils";
import { WebhooksListing } from "@/features/webhooks/webhooks-listing";

const {
  mockUseWebhookSubscriptions,
  mockCreateMutateAsync,
  mockUpdateMutateAsync,
  mockDeleteMutateAsync,
  mockDeletePending,
  mockRotateMutateAsync,
  mockRefetch,
  mockToastSuccess,
  mockToastError,
} = vi.hoisted(() => ({
  mockUseWebhookSubscriptions: vi.fn(),
  mockCreateMutateAsync: vi.fn(),
  mockUpdateMutateAsync: vi.fn(),
  mockDeleteMutateAsync: vi.fn(),
  mockDeletePending: { value: false },
  mockRotateMutateAsync: vi.fn(),
  mockRefetch: vi.fn(),
  mockToastSuccess: vi.fn(),
  mockToastError: vi.fn(),
}));

vi.mock(
  "@workspace/api-hooks/ordering/webhooks/useWebhookSubscriptions",
  () => ({
    default: mockUseWebhookSubscriptions,
  }),
);

vi.mock("@workspace/api-hooks/ordering/webhooks/useWebhookSigningKeys", () => ({
  default: () => ({
    data: undefined,
    isLoading: false,
    isError: false,
  }),
}));

vi.mock(
  "@workspace/api-hooks/ordering/webhooks/useCreateWebhookSubscription",
  () => ({
    default: () => ({ mutateAsync: mockCreateMutateAsync, isPending: false }),
  }),
);

vi.mock(
  "@workspace/api-hooks/ordering/webhooks/useUpdateWebhookSubscription",
  () => ({
    default: () => ({ mutateAsync: mockUpdateMutateAsync, isPending: false }),
  }),
);

vi.mock(
  "@workspace/api-hooks/ordering/webhooks/useDeleteWebhookSubscription",
  () => ({
    default: () => ({
      mutateAsync: mockDeleteMutateAsync,
      isPending: mockDeletePending.value,
    }),
  }),
);

vi.mock(
  "@workspace/api-hooks/ordering/webhooks/useRotateWebhookSecret",
  () => ({
    default: () => ({ mutateAsync: mockRotateMutateAsync, isPending: false }),
  }),
);

vi.mock("sonner", () => ({
  toast: {
    success: mockToastSuccess,
    error: mockToastError,
  },
}));

const sampleSubscriptions: WebhookSubscription[] = [
  {
    id: "sub-1",
    name: "Partner ERP",
    targetUrl: "https://partner.example.com/webhooks",
    eventTypes: ["order.placed", "order.completed"],
    isActive: true,
    maskedSigningSecret: "whsec_****1234",
    hasPreviousSecret: false,
    createdAt: "2026-12-01T00:00:00.000Z",
  },
  {
    id: "sub-2",
    name: "Billing Service",
    targetUrl: "https://billing.example.com/webhooks",
    eventTypes: ["order.cancelled"],
    isActive: false,
    maskedSigningSecret: "whsec_****5678",
    hasPreviousSecret: false,
    createdAt: "2026-12-02T00:00:00.000Z",
  },
];

describe("WebhooksListing", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockDeletePending.value = false;
  });

  it("renders loading skeletons when loading", () => {
    mockUseWebhookSubscriptions.mockReturnValue({
      data: undefined,
      isLoading: true,
      isError: false,
      refetch: mockRefetch,
    });

    const { container } = renderWithProviders(<WebhooksListing />);
    expect(container.querySelectorAll("tbody tr")).toHaveLength(4);
  });

  it("renders empty state when there are no subscriptions", () => {
    mockUseWebhookSubscriptions.mockReturnValue({
      data: { items: [], totalCount: 0 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhooksListing />);

    expect(
      screen.getByText("No webhook subscriptions registered yet."),
    ).toBeInTheDocument();
  });

  it("renders error state and retries", () => {
    mockUseWebhookSubscriptions.mockReturnValue({
      data: undefined,
      isLoading: false,
      isError: true,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhooksListing />);

    expect(
      screen.getByText("Failed to load webhook subscriptions."),
    ).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Retry" }));
    expect(mockRefetch).toHaveBeenCalledTimes(1);
  });

  it("creates a subscription and reveals the signing secret dialog", async () => {
    mockCreateMutateAsync.mockResolvedValueOnce({
      id: "sub-new",
      signingSecret: "whsec_created_secret",
    });
    mockUseWebhookSubscriptions.mockReturnValue({
      data: { items: sampleSubscriptions, totalCount: 2 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhooksListing />);

    fireEvent.click(screen.getByRole("button", { name: "New Subscription" }));

    fireEvent.change(screen.getByLabelText("Name"), {
      target: { value: "Warehouse" },
    });
    fireEvent.change(screen.getByLabelText("Target URL"), {
      target: { value: "https://warehouse.example.com/hook" },
    });
    fireEvent.click(
      screen.getByRole("button", { name: "Create Subscription" }),
    );

    await waitFor(() => {
      expect(mockCreateMutateAsync).toHaveBeenCalled();
      expect(mockToastSuccess).toHaveBeenCalledWith(
        "Webhook subscription created",
      );
      expect(
        screen.getByText("Subscription Created — Save Your Secret"),
      ).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole("button", { name: "Done" }));
    await waitFor(() => {
      expect(
        screen.queryByText("Subscription Created — Save Your Secret"),
      ).not.toBeInTheDocument();
    });
  });

  it("shows error toast when creating a subscription fails", async () => {
    mockCreateMutateAsync.mockRejectedValueOnce(new Error("boom"));
    mockUseWebhookSubscriptions.mockReturnValue({
      data: { items: sampleSubscriptions, totalCount: 2 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhooksListing />);

    fireEvent.click(screen.getByRole("button", { name: "New Subscription" }));
    fireEvent.change(screen.getByLabelText("Name"), {
      target: { value: "Warehouse" },
    });
    fireEvent.change(screen.getByLabelText("Target URL"), {
      target: { value: "https://warehouse.example.com/hook" },
    });
    fireEvent.click(
      screen.getByRole("button", { name: "Create Subscription" }),
    );

    await waitFor(() => {
      expect(mockToastError).toHaveBeenCalledWith(
        "Failed to create webhook subscription",
      );
    });
  });

  it("edits a subscription and handles update error", async () => {
    mockUpdateMutateAsync
      .mockResolvedValueOnce(undefined)
      .mockRejectedValueOnce(new Error("boom"));
    mockUseWebhookSubscriptions.mockReturnValue({
      data: { items: sampleSubscriptions, totalCount: 2 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhooksListing />);

    fireEvent.click(screen.getByRole("button", { name: "Edit Partner ERP" }));
    fireEvent.change(screen.getByLabelText("Name"), {
      target: { value: "Partner ERP v2" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Save Changes" }));

    await waitFor(() => {
      expect(mockUpdateMutateAsync).toHaveBeenCalledWith({
        id: "sub-1",
        body: {
          name: "Partner ERP v2",
          targetUrl: "https://partner.example.com/webhooks",
          eventTypes: ["order.placed", "order.completed"],
          isActive: true,
        },
      });
      expect(mockToastSuccess).toHaveBeenCalledWith(
        "Webhook subscription updated",
      );
    });

    // Trigger failure path
    fireEvent.click(screen.getByRole("button", { name: "Edit Partner ERP" }));
    fireEvent.click(screen.getByRole("button", { name: "Save Changes" }));

    await waitFor(() => {
      expect(mockToastError).toHaveBeenCalledWith(
        "Failed to update webhook subscription",
      );
    });
  });

  it("rotates a secret and handles rotation error", async () => {
    mockRotateMutateAsync
      .mockResolvedValueOnce({
        signingSecret: "whsec_rotated",
        previousSecretExpiresAt: "2026-12-30T00:00:00.000Z",
      })
      .mockRejectedValueOnce(new Error("boom"));
    mockUseWebhookSubscriptions.mockReturnValue({
      data: { items: sampleSubscriptions, totalCount: 2 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhooksListing />);

    fireEvent.click(
      screen.getByRole("button", { name: "Rotate secret for Partner ERP" }),
    );

    await waitFor(() => {
      expect(mockRotateMutateAsync).toHaveBeenCalledWith({ id: "sub-1" });
      expect(mockToastSuccess).toHaveBeenCalledWith("Signing secret rotated");
      expect(
        screen.getByText("New Secret for Partner ERP"),
      ).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole("button", { name: "Done" }));

    fireEvent.click(
      screen.getByRole("button", { name: "Rotate secret for Billing Service" }),
    );

    await waitFor(() => {
      expect(mockToastError).toHaveBeenCalledWith(
        "Failed to rotate signing secret",
      );
    });
  });

  it("deletes a subscription, cancels delete, and handles delete error", async () => {
    mockDeleteMutateAsync
      .mockResolvedValueOnce(undefined)
      .mockRejectedValueOnce(new Error("boom"));
    mockUseWebhookSubscriptions.mockReturnValue({
      data: { items: sampleSubscriptions, totalCount: 2 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhooksListing />);

    // Cancel flow
    fireEvent.click(screen.getByRole("button", { name: "Delete Partner ERP" }));
    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));

    // Confirm success flow
    fireEvent.click(screen.getByRole("button", { name: "Delete Partner ERP" }));
    fireEvent.click(screen.getByRole("button", { name: "Delete" }));

    await waitFor(() => {
      expect(mockDeleteMutateAsync).toHaveBeenCalledWith("sub-1");
      expect(mockToastSuccess).toHaveBeenCalledWith(
        "Webhook subscription deleted",
      );
    });

    // Confirm failure flow
    fireEvent.click(
      screen.getByRole("button", { name: "Delete Billing Service" }),
    );
    fireEvent.click(screen.getByRole("button", { name: "Delete" }));

    await waitFor(() => {
      expect(mockToastError).toHaveBeenCalledWith(
        "Failed to delete webhook subscription",
      );
    });
  });

  it("paginates subscriptions", () => {
    mockUseWebhookSubscriptions.mockReturnValue({
      data: { items: sampleSubscriptions, totalCount: 45 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhooksListing />);

    expect(screen.getByText("Page 1 of 3 (45 total)")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Next" }));
    expect(screen.getByText("Page 2 of 3 (45 total)")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Previous" }));
    expect(screen.getByText("Page 1 of 3 (45 total)")).toBeInTheDocument();
  });

  it("shows pending state while deleting a subscription", () => {
    mockDeletePending.value = true;
    mockUseWebhookSubscriptions.mockReturnValue({
      data: { items: sampleSubscriptions, totalCount: 2 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhooksListing />);

    fireEvent.click(screen.getByRole("button", { name: "Delete Partner ERP" }));
    expect(screen.getByRole("button", { name: "Deleting..." })).toBeDisabled();
  });

  it("renders auto-disabled status, consecutive failure counts, and handles re-enable success and error", async () => {
    mockUpdateMutateAsync
      .mockResolvedValueOnce(undefined)
      .mockRejectedValueOnce(new Error("boom"));

    const subscriptionsWithFailures: WebhookSubscription[] = [
      {
        id: "sub-single-fail",
        name: "Single Fail Hook",
        targetUrl: "https://single.example.com/webhooks",
        eventTypes: ["order.placed"],
        isActive: true,
        maskedSigningSecret: "whsec_****1111",
        hasPreviousSecret: false,
        consecutiveFailureCount: 1,
        createdAt: "2026-12-01T00:00:00.000Z",
      },
      {
        id: "sub-auto-disabled",
        name: "Broken Hook",
        targetUrl: "https://broken.example.com/webhooks",
        eventTypes: ["order.completed"],
        isActive: false,
        maskedSigningSecret: "whsec_****2222",
        hasPreviousSecret: false,
        consecutiveFailureCount: 5,
        disabledReason: "Endpoint returned HTTP 410 Gone",
        createdAt: "2026-12-02T00:00:00.000Z",
      },
    ];

    mockUseWebhookSubscriptions.mockReturnValue({
      data: { items: subscriptionsWithFailures, totalCount: 2 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhooksListing />);

    expect(screen.getByText("1 consecutive failure")).toBeInTheDocument();
    expect(screen.getByText("Auto-disabled")).toBeInTheDocument();
    expect(screen.getByText("5 consecutive failures")).toBeInTheDocument();
    expect(
      screen.getByText("Endpoint returned HTTP 410 Gone"),
    ).toBeInTheDocument();

    fireEvent.click(
      screen.getByRole("button", { name: "Re-enable Broken Hook" }),
    );

    await waitFor(() => {
      expect(mockUpdateMutateAsync).toHaveBeenCalledWith({
        id: "sub-auto-disabled",
        body: {
          name: "Broken Hook",
          targetUrl: "https://broken.example.com/webhooks",
          eventTypes: ["order.completed"],
          isActive: true,
        },
      });
      expect(mockToastSuccess).toHaveBeenCalledWith(
        "Webhook subscription re-enabled",
      );
    });

    fireEvent.click(
      screen.getByRole("button", { name: "Re-enable Broken Hook" }),
    );

    await waitFor(() => {
      expect(mockToastError).toHaveBeenCalledWith(
        "Failed to re-enable webhook subscription",
      );
    });
  });
});
