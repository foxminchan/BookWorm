import type { ReactNode } from "react";

import { act, fireEvent } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { renderWithProviders, screen } from "@/__tests__/utils/test-utils";
import { ChatBotContent } from "@/features/chat/chat-bot-content";

const mockUseOnlineStatus = vi.hoisted(() => vi.fn());

vi.mock("@copilotkit/react-core", () => ({
  CopilotKitProvider: ({ children }: { children: ReactNode }) => (
    <>{children}</>
  ),
  useAgent: () => ({
    agent: {
      subscribe: vi.fn(() => ({ unsubscribe: vi.fn() })),
    },
  }),
  CopilotSidebar: ({
    agentId,
    defaultOpen,
    labels,
  }: {
    agentId?: string;
    defaultOpen?: boolean;
    labels?: Record<string, string>;
  }) => (
    <div
      data-testid="copilot-sidebar"
      data-agent-id={agentId}
      data-default-open={String(defaultOpen)}
      data-title={labels?.modalHeaderTitle}
      role="dialog"
    >
      <button type="button" data-testid="first-focusable">
        First
      </button>
      <button type="button" data-testid="last-focusable">
        Last
      </button>
    </div>
  ),
}));

vi.mock("@copilotkit/react-core/v2/styles.css", () => ({}));
vi.mock("@/styles/copilot.css", () => ({}));

vi.mock("@/env.mjs", () => ({
  env: {
    NEXT_PUBLIC_COPILOT_AGENT_NAME: "bookworm-agent",
  },
}));

vi.mock("@workspace/ui/hooks/useOnlineStatus", () => ({
  useOnlineStatus: mockUseOnlineStatus,
}));

vi.mock("@/features/chat/hooks/useChatAgentState", () => ({
  useChatAgentState: vi.fn(),
}));
vi.mock("@/features/chat/hooks/useChatSuggestions", () => ({
  useChatSuggestions: vi.fn(),
}));
vi.mock("@/features/chat/hooks/useBasketContext", () => ({
  useBasketContext: vi.fn(),
}));
vi.mock("@/features/chat/hooks/useUserContext", () => ({
  useUserContext: vi.fn(),
}));
vi.mock("@/features/chat/hooks/useBookSearchActions", () => ({
  useBookSearchActions: vi.fn(),
}));
vi.mock("@/features/chat/hooks/useA2UIComponents", () => ({
  useA2UIComponents: vi.fn(),
}));
vi.mock("@/features/chat/hooks/useRouteDisambiguation", () => ({
  useRouteDisambiguation: vi.fn(),
}));
vi.mock("@/features/chat/hooks/useBasketActions", () => ({
  useBasketActions: () => ({
    ConfirmationDialog: () => <div data-testid="confirmation-dialog" />,
    liveRegion: <div data-testid="live-region" />,
  }),
}));

describe("ChatBotContent", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockUseOnlineStatus.mockReturnValue(true);
  });

  async function openChat(user: ReturnType<typeof userEvent.setup>) {
    await user.click(
      screen.getByRole("button", { name: "Open BookWorm Literary Guide chat" }),
    );
  }

  it("renders trigger button, confirmation dialog, and live region without stealing focus on mount", () => {
    renderWithProviders(<ChatBotContent />);

    expect(screen.getByTestId("confirmation-dialog")).toBeInTheDocument();
    expect(screen.getByTestId("live-region")).toBeInTheDocument();
    const triggerButton = screen.getByRole("button", {
      name: "Open BookWorm Literary Guide chat",
    });
    expect(triggerButton).toBeInTheDocument();
    expect(document.activeElement).not.toBe(triggerButton);
    expect(screen.queryByTestId("copilot-sidebar")).not.toBeInTheDocument();
  });

  it("opens chat dialog when trigger button is clicked", async () => {
    const user = userEvent.setup();
    renderWithProviders(<ChatBotContent />);

    await openChat(user);

    const sidebar = screen.getByTestId("copilot-sidebar");
    expect(sidebar).toBeInTheDocument();
    expect(sidebar).toHaveAttribute("data-agent-id", "bookworm-agent");
    expect(sidebar).toHaveAttribute("data-default-open", "true");
    expect(sidebar).toHaveAttribute("data-title", "BookWorm Literary Guide");
  });

  it("traps focus within the open dialog on Tab and Shift+Tab", async () => {
    const user = userEvent.setup();
    renderWithProviders(<ChatBotContent />);

    await openChat(user);

    const firstBtn = screen.getByTestId("first-focusable");
    const lastBtn = screen.getByTestId("last-focusable");

    lastBtn.focus();
    expect(document.activeElement).toBe(lastBtn);

    fireEvent.keyDown(document, { key: "Tab", shiftKey: false });
    expect(document.activeElement).toBe(firstBtn);

    fireEvent.keyDown(document, { key: "Tab", shiftKey: true });
    expect(document.activeElement).toBe(lastBtn);

    // Tab when not on lastElement should not wrap focus
    firstBtn.focus();
    fireEvent.keyDown(document, { key: "Tab", shiftKey: false });
    expect(document.activeElement).toBe(firstBtn);

    // Shift+Tab when not on firstElement should not wrap focus
    lastBtn.focus();
    fireEvent.keyDown(document, { key: "Tab", shiftKey: true });
    expect(document.activeElement).toBe(lastBtn);

    // Non-Tab key should not change focus
    fireEvent.keyDown(document, { key: "ArrowDown" });
    expect(document.activeElement).toBe(lastBtn);
  });

  it("closes chat and restores focus to trigger button on Escape key", async () => {
    const user = userEvent.setup();
    renderWithProviders(<ChatBotContent />);

    await openChat(user);

    expect(screen.getByTestId("copilot-sidebar")).toBeInTheDocument();

    fireEvent.keyDown(document, { key: "Escape" });

    expect(screen.queryByTestId("copilot-sidebar")).not.toBeInTheDocument();
    const triggerButton = screen.getByRole("button", {
      name: "Open BookWorm Literary Guide chat",
    });
    expect(document.activeElement).toBe(triggerButton);
  });

  it("renders offline indicator when offline", async () => {
    mockUseOnlineStatus.mockReturnValue(false);
    const user = userEvent.setup();
    renderWithProviders(<ChatBotContent />);

    await openChat(user);

    expect(screen.getByLabelText("You are offline")).toBeInTheDocument();
    expect(screen.getByText("Offline")).toBeInTheDocument();
  });

  it("shows error fallback on copilot/agent ErrorEvent and resets on Retry", async () => {
    const user = userEvent.setup();
    renderWithProviders(<ChatBotContent />);

    await openChat(user);

    // Unrelated error should be ignored
    act(() => {
      globalThis.dispatchEvent(
        new ErrorEvent("error", {
          message: "unrelated error",
          error: new Error("unrelated"),
        }),
      );
    });
    expect(screen.queryByText("Something went wrong")).not.toBeInTheDocument();

    // Copilot error should trigger fallback
    act(() => {
      globalThis.dispatchEvent(
        new ErrorEvent("error", {
          message: "copilot connection failed",
          error: new Error("copilot connection failed"),
          cancelable: true,
        }),
      );
    });

    expect(screen.getByText("Something went wrong")).toBeInTheDocument();
    expect(
      screen.getByText("The chat encountered an error. Please try again."),
    ).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Retry" }));

    // Reset closes the chat and returns focus to the trigger button
    const triggerButton = screen.getByRole("button", {
      name: "Open BookWorm Literary Guide chat",
    });
    expect(triggerButton).toBeInTheDocument();
    expect(document.activeElement).toBe(triggerButton);
  });
});
