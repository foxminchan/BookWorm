import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { UnavailableChatDialog } from "@/features/chat/unavailable-chat-dialog";

describe("UnavailableChatDialog", () => {
  const mockOnClose = vi.fn();

  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("renders nothing when closed and ignores Escape key", () => {
    const { container } = render(
      <UnavailableChatDialog isOpen={false} onClose={mockOnClose} />,
    );

    expect(container.firstChild).toBeNull();
    fireEvent.keyDown(document, { key: "Escape" });
    expect(mockOnClose).not.toHaveBeenCalled();
  });

  it("renders default unavailable state", () => {
    render(<UnavailableChatDialog isOpen onClose={mockOnClose} />);

    expect(screen.getByText("Chat unavailable")).toBeInTheDocument();
    expect(screen.getByText("Chat Unavailable")).toBeInTheDocument();
    expect(
      screen.getByText(
        "The chat feature is currently unavailable. Please try again later.",
      ),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole("link", { name: /sign in/i }),
    ).not.toBeInTheDocument();
  });

  it("renders disabled state", () => {
    render(
      <UnavailableChatDialog isOpen onClose={mockOnClose} reason="disabled" />,
    );

    expect(screen.getByText("Coming Soon")).toBeInTheDocument();
    expect(screen.getByText("Feature in Development")).toBeInTheDocument();
    expect(
      screen.getByText(
        "Our AI chat assistant is currently under development and will be available soon. Stay tuned!",
      ),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole("link", { name: /sign in/i }),
    ).not.toBeInTheDocument();
  });

  it("renders unauthenticated state with sign in link", () => {
    render(
      <UnavailableChatDialog
        isOpen
        onClose={mockOnClose}
        reason="unauthenticated"
      />,
    );

    expect(screen.getByText("Sign in required")).toBeInTheDocument();
    expect(screen.getByText("Sign in to Chat")).toBeInTheDocument();
    expect(
      screen.getByText(
        "Please sign in to your account to chat with our AI literary assistant.",
      ),
    ).toBeInTheDocument();
    expect(screen.getByRole("link", { name: /sign in/i })).toHaveAttribute(
      "href",
      "/login",
    );
  });

  it("calls onClose on Escape key and ignores other keys", () => {
    render(<UnavailableChatDialog isOpen onClose={mockOnClose} />);

    fireEvent.keyDown(document, { key: "Enter" });
    expect(mockOnClose).not.toHaveBeenCalled();

    fireEvent.keyDown(document, { key: "Escape" });
    expect(mockOnClose).toHaveBeenCalledTimes(1);
  });

  it("calls onClose when clicking backdrop or close button", async () => {
    const user = userEvent.setup();
    render(<UnavailableChatDialog isOpen onClose={mockOnClose} />);

    await user.click(screen.getByRole("button", { name: "Close chat dialog" }));
    await user.click(screen.getByRole("button", { name: "Close dialog" }));

    expect(mockOnClose).toHaveBeenCalledTimes(2);
  });
});
