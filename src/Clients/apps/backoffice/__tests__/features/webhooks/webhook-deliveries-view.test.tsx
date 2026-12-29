import { fireEvent, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import type { WebhookDelivery } from "@workspace/types/ordering/webhooks";

import { renderWithProviders, userEvent } from "@/__tests__/utils/test-utils";
import { WebhookDeliveriesView } from "@/features/webhooks/webhook-deliveries-view";

const {
  mockUseWebhookSubscription,
  mockUseWebhookDeliveries,
  mockReplayMutateAsync,
  mockRefetch,
  mockToastSuccess,
  mockToastError,
} = vi.hoisted(() => ({
  mockUseWebhookSubscription: vi.fn(),
  mockUseWebhookDeliveries: vi.fn(),
  mockReplayMutateAsync: vi.fn(),
  mockRefetch: vi.fn(),
  mockToastSuccess: vi.fn(),
  mockToastError: vi.fn(),
}));

vi.mock(
  "@workspace/api-hooks/ordering/webhooks/useWebhookSubscription",
  () => ({
    default: mockUseWebhookSubscription,
  }),
);

vi.mock("@workspace/api-hooks/ordering/webhooks/useWebhookDeliveries", () => ({
  default: mockUseWebhookDeliveries,
}));

vi.mock(
  "@workspace/api-hooks/ordering/webhooks/useReplayWebhookDelivery",
  () => ({
    default: () => ({ mutateAsync: mockReplayMutateAsync, isPending: false }),
  }),
);

vi.mock("sonner", () => ({
  toast: {
    success: mockToastSuccess,
    error: mockToastError,
  },
}));

const sampleDeliveries: WebhookDelivery[] = [
  {
    id: "del-1",
    subscriptionId: "sub-1",
    eventId: "evt-1",
    eventType: "order.placed",
    status: "Succeeded",
    attemptCount: 1,
    lastResponseStatusCode: 200,
    lastError: null,
    createdAt: "2026-12-29T01:00:00.000Z",
  },
  {
    id: "del-2",
    subscriptionId: "sub-1",
    eventId: "evt-2",
    eventType: "order.completed",
    status: "Failed",
    attemptCount: 3,
    lastResponseStatusCode: 500,
    lastError: "Internal Server Error",
    createdAt: "2026-12-29T02:00:00.000Z",
  },
  {
    id: "del-3",
    subscriptionId: "sub-1",
    eventId: "evt-3",
    eventType: "order.cancelled",
    status: "DeadLettered",
    attemptCount: 5,
    lastResponseStatusCode: null,
    lastError: "Timeout",
    createdAt: "2026-12-29T03:00:00.000Z",
  },
  {
    id: "del-4",
    subscriptionId: "sub-1",
    eventId: "evt-4",
    eventType: "order.placed",
    status: "Pending",
    attemptCount: 0,
    lastResponseStatusCode: null,
    lastError: null,
    createdAt: "2026-12-29T04:00:00.000Z",
  },
];

describe("WebhookDeliveriesView", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockUseWebhookSubscription.mockReturnValue({
      data: {
        id: "sub-1",
        name: "Partner ERP",
        targetUrl: "https://partner.example.com/hook",
      },
    });
  });

  it("renders loading skeletons when loading", () => {
    mockUseWebhookDeliveries.mockReturnValue({
      data: undefined,
      isLoading: true,
      isError: false,
      refetch: mockRefetch,
    });

    const { container } = renderWithProviders(
      <WebhookDeliveriesView subscriptionId="sub-1" />,
    );

    expect(screen.getByText("Partner ERP Deliveries")).toBeInTheDocument();
    expect(container.querySelectorAll("tbody tr")).toHaveLength(4);
  });

  it("renders fallback title and empty state when no subscription or deliveries exist", () => {
    mockUseWebhookSubscription.mockReturnValue({ data: undefined });
    mockUseWebhookDeliveries.mockReturnValue({
      data: { items: [], totalCount: 0 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhookDeliveriesView subscriptionId="sub-1" />);

    expect(screen.getByText("Webhook Deliveries")).toBeInTheDocument();
    expect(screen.getByText("No deliveries recorded yet.")).toBeInTheDocument();
  });

  it("renders error state and retries on click", () => {
    mockUseWebhookDeliveries.mockReturnValue({
      data: undefined,
      isLoading: false,
      isError: true,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhookDeliveriesView subscriptionId="sub-1" />);

    expect(
      screen.getByText("Failed to load webhook deliveries."),
    ).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Retry" }));
    expect(mockRefetch).toHaveBeenCalledTimes(1);
  });

  it("renders deliveries with badges and replays failed delivery successfully", async () => {
    mockReplayMutateAsync.mockResolvedValueOnce(undefined);
    mockUseWebhookDeliveries.mockReturnValue({
      data: { items: sampleDeliveries, totalCount: 4 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhookDeliveriesView subscriptionId="sub-1" />);

    expect(screen.getByText("Succeeded")).toBeInTheDocument();
    expect(screen.getByText("Failed")).toBeInTheDocument();
    expect(screen.getByText("DeadLettered")).toBeInTheDocument();
    expect(screen.getByText("Pending")).toBeInTheDocument();
    expect(screen.getByText("Internal Server Error")).toBeInTheDocument();

    const replayButtons = screen.getAllByRole("button", { name: "Replay" });
    expect(replayButtons).toHaveLength(2);

    fireEvent.click(replayButtons[0]!);

    await waitFor(() => {
      expect(mockReplayMutateAsync).toHaveBeenCalledWith({
        deliveryId: "del-2",
        subscriptionId: "sub-1",
      });
      expect(mockToastSuccess).toHaveBeenCalledWith(
        "Delivery re-enqueued for replay",
      );
    });
  });

  it("shows error toast when replay fails", async () => {
    mockReplayMutateAsync.mockRejectedValueOnce(new Error("boom"));
    mockUseWebhookDeliveries.mockReturnValue({
      data: { items: [sampleDeliveries[1]!], totalCount: 1 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhookDeliveriesView subscriptionId="sub-1" />);

    fireEvent.click(screen.getByRole("button", { name: "Replay" }));

    await waitFor(() => {
      expect(mockToastError).toHaveBeenCalledWith(
        "Failed to replay webhook delivery",
      );
    });
  });

  it("refreshes, filters by status, and paginates deliveries", async () => {
    mockUseWebhookDeliveries.mockReturnValue({
      data: { items: sampleDeliveries, totalCount: 45 },
      isLoading: false,
      isError: false,
      refetch: mockRefetch,
    });

    renderWithProviders(<WebhookDeliveriesView subscriptionId="sub-1" />);

    fireEvent.click(screen.getByRole("button", { name: "Refresh" }));
    expect(mockRefetch).toHaveBeenCalledTimes(1);

    expect(screen.getByText("Page 1 of 3 (45 total)")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Next" }));
    expect(screen.getByText("Page 2 of 3 (45 total)")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Previous" }));
    expect(screen.getByText("Page 1 of 3 (45 total)")).toBeInTheDocument();

    // Open status select and choose Failed, then All
    const user = userEvent.setup();
    await user.click(
      screen.getByRole("combobox", { name: "Filter by status" }),
    );
    await user.click(await screen.findByRole("option", { name: "Failed" }));
    await waitFor(() => {
      expect(mockUseWebhookDeliveries).toHaveBeenLastCalledWith("sub-1", {
        status: "Failed",
        pageIndex: 1,
        pageSize: 20,
      });
    });

    await user.click(
      screen.getByRole("combobox", { name: "Filter by status" }),
    );
    await user.click(await screen.findByRole("option", { name: "All" }));
    await waitFor(() => {
      expect(mockUseWebhookDeliveries).toHaveBeenLastCalledWith("sub-1", {
        status: undefined,
        pageIndex: 1,
        pageSize: 20,
      });
    });
  });
});
