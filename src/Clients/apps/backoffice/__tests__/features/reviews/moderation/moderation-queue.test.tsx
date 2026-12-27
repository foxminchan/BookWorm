import { fireEvent, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { createMockFeedback } from "@/__tests__/factories";
import { renderWithProviders } from "@/__tests__/utils/test-utils";
import { ModerationQueue } from "@/features/reviews/moderation/moderation-queue";

const {
  mockUseModerationQueue,
  mockApproveAsync,
  mockRejectAsync,
  mockToastSuccess,
  mockToastError,
} = vi.hoisted(() => ({
  mockUseModerationQueue: vi.fn(),
  mockApproveAsync: vi.fn(),
  mockRejectAsync: vi.fn(),
  mockToastSuccess: vi.fn(),
  mockToastError: vi.fn(),
}));

vi.mock("@workspace/api-hooks/rating/useModerationQueue", () => ({
  default: mockUseModerationQueue,
}));

vi.mock("@workspace/api-hooks/rating/useApproveFeedback", () => ({
  default: () => ({ mutateAsync: mockApproveAsync }),
}));

vi.mock("@workspace/api-hooks/rating/useRejectFeedback", () => ({
  default: () => ({ mutateAsync: mockRejectAsync }),
}));

vi.mock("@workspace/ui/components/sonner", () => ({
  toast: {
    success: mockToastSuccess,
    error: mockToastError,
  },
}));

describe("ModerationQueue", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("should render loading state", () => {
    mockUseModerationQueue.mockReturnValue({
      data: undefined,
      isLoading: true,
    });

    renderWithProviders(<ModerationQueue />);

    expect(screen.getByText("Loading moderation queue...")).toBeInTheDocument();
  });

  it("should render empty state when no items exist", () => {
    mockUseModerationQueue.mockReturnValue({
      data: undefined,
      isLoading: false,
    });

    renderWithProviders(<ModerationQueue />);

    expect(
      screen.getByText("No flagged reviews awaiting moderation."),
    ).toBeInTheDocument();
    expect(screen.getByText("0 flagged")).toBeInTheDocument();
  });

  it("should render flagged reviews with fallbacks and moderation reason", () => {
    const items = [
      createMockFeedback({
        id: "fb-1",
        bookId: "book-1",
        firstName: "Alice",
        lastName: "Johnson",
        comment: "Looks suspicious",
        rating: 4,
        moderationStatus: "Flagged",
        moderationReason: "Possible spam",
      }),
      createMockFeedback({
        id: "fb-2",
        bookId: "book-2",
        firstName: null,
        lastName: null,
        comment: null,
        rating: 2,
        moderationStatus: undefined,
        moderationReason: null,
      }),
    ];

    mockUseModerationQueue.mockReturnValue({
      data: { items, totalCount: 2 },
      isLoading: false,
    });

    renderWithProviders(<ModerationQueue />);

    expect(screen.getByText("Alice Johnson")).toBeInTheDocument();
    expect(screen.getByText("Looks suspicious")).toBeInTheDocument();
    expect(screen.getByText("Reason: Possible spam")).toBeInTheDocument();
    expect(screen.getByText("Anonymous")).toBeInTheDocument();
    expect(screen.getByText("No comment")).toBeInTheDocument();
    expect(screen.getByText("2 flagged")).toBeInTheDocument();
  });

  it("should switch status between Flagged and Pending and reset page", () => {
    mockUseModerationQueue.mockReturnValue({
      data: {
        items: [createMockFeedback({ id: "fb-page-1" })],
        totalCount: 45,
      },
      isLoading: false,
    });

    renderWithProviders(<ModerationQueue />);

    fireEvent.click(screen.getByRole("button", { name: "Next" }));
    expect(mockUseModerationQueue).toHaveBeenLastCalledWith({
      status: "Flagged",
      pageIndex: 2,
      pageSize: 20,
    });

    fireEvent.click(screen.getByRole("button", { name: "Pending" }));
    expect(mockUseModerationQueue).toHaveBeenLastCalledWith({
      status: "Pending",
      pageIndex: 1,
      pageSize: 20,
    });
    expect(screen.getByText("45 pending")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Next" }));
    fireEvent.click(screen.getByRole("button", { name: "Previous" }));
    expect(mockUseModerationQueue).toHaveBeenLastCalledWith({
      status: "Pending",
      pageIndex: 1,
      pageSize: 20,
    });
  });

  it("should approve a review and trigger success and error toasts", async () => {
    const feedback = createMockFeedback({
      id: "fb-approve",
      bookId: "book-1",
      firstName: "Jane",
      lastName: "Doe",
      moderationStatus: "Flagged",
    });

    mockUseModerationQueue.mockReturnValue({
      data: { items: [feedback], totalCount: 1 },
      isLoading: false,
    });

    mockApproveAsync.mockImplementationOnce(
      async (_vars, options?: { onSuccess?: () => void }) => {
        options?.onSuccess?.();
      },
    );

    renderWithProviders(<ModerationQueue />);

    fireEvent.click(
      screen.getByRole("button", { name: "Approve review from Jane Doe" }),
    );

    await waitFor(() => {
      expect(mockApproveAsync).toHaveBeenCalledWith(
        { id: "fb-approve", bookId: "book-1" },
        expect.objectContaining({
          onSuccess: expect.any(Function),
          onError: expect.any(Function),
        }),
      );
      expect(mockToastSuccess).toHaveBeenCalledWith(
        "Review approved and published",
      );
    });

    const consoleErrorSpy = vi
      .spyOn(console, "error")
      .mockImplementation(() => {});
    const approveError = new Error("approve failed");
    mockApproveAsync.mockImplementationOnce(
      async (_vars, options?: { onError?: () => void }) => {
        options?.onError?.();
        throw approveError;
      },
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Approve review from Jane Doe" }),
    );

    await waitFor(() => {
      expect(mockToastError).toHaveBeenCalledWith("Failed to approve review");
      expect(consoleErrorSpy).toHaveBeenCalledWith("Failed to approve review", {
        feedbackId: "fb-approve",
        bookId: "book-1",
        error: approveError,
      });
    });

    consoleErrorSpy.mockRestore();
  });

  it("should reject a review and handle success and error callbacks", async () => {
    const withReason = createMockFeedback({
      id: "fb-reject-1",
      bookId: "book-1",
      firstName: "John",
      lastName: "Smith",
      moderationReason: "Abusive language",
    });
    const withoutReason = createMockFeedback({
      id: "fb-reject-2",
      bookId: "book-2",
      firstName: "Sam",
      lastName: "Lee",
      moderationReason: null,
    });

    mockUseModerationQueue.mockReturnValue({
      data: { items: [withReason, withoutReason], totalCount: 2 },
      isLoading: false,
    });

    mockRejectAsync.mockImplementationOnce(
      async (_vars, options?: { onSuccess?: () => void }) => {
        options?.onSuccess?.();
      },
    );

    renderWithProviders(<ModerationQueue />);

    fireEvent.click(
      screen.getByRole("button", { name: "Reject review from John Smith" }),
    );

    await waitFor(() => {
      expect(mockRejectAsync).toHaveBeenCalledWith(
        {
          id: "fb-reject-1",
          bookId: "book-1",
          reason: "Abusive language",
        },
        expect.any(Object),
      );
      expect(mockToastSuccess).toHaveBeenCalledWith("Review rejected");
    });

    const consoleErrorSpy = vi
      .spyOn(console, "error")
      .mockImplementation(() => {});
    const rejectError = new Error("reject failed");
    mockRejectAsync.mockImplementationOnce(
      async (_vars, options?: { onError?: () => void }) => {
        options?.onError?.();
        throw rejectError;
      },
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Reject review from Sam Lee" }),
    );

    await waitFor(() => {
      expect(mockRejectAsync).toHaveBeenCalledWith(
        {
          id: "fb-reject-2",
          bookId: "book-2",
          reason: undefined,
        },
        expect.any(Object),
      );
      expect(mockToastError).toHaveBeenCalledWith("Failed to reject review");
      expect(consoleErrorSpy).toHaveBeenCalledWith("Failed to reject review", {
        feedbackId: "fb-reject-2",
        bookId: "book-2",
        error: rejectError,
      });
    });

    consoleErrorSpy.mockRestore();
  });
});
