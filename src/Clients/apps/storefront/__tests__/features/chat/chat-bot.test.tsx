import { createRef } from "react";

import { act, fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ChatBot, type ChatBotRef } from "@/features/chat/chat-bot";

const mockUseAtomValue = vi.hoisted(() => vi.fn());
const mockUseSession = vi.hoisted(() => vi.fn());
const mockEnv = vi.hoisted(() => ({
  NEXT_PUBLIC_GATEWAY_HTTPS: "",
  NEXT_PUBLIC_GATEWAY_HTTP: "",
  NEXT_PUBLIC_COPILOT_ENABLED: true,
}));

vi.mock("jotai", async (importOriginal) => {
  const actual = await importOriginal<typeof import("jotai")>();
  return {
    ...actual,
    useAtomValue: mockUseAtomValue,
  };
});

vi.mock("@workspace/storefront-shell/auth-client", () => ({
  useSession: mockUseSession,
}));

vi.mock("@/env.mjs", () => ({
  env: mockEnv,
}));

vi.mock("@/features/chat/chat-bot-content", () => ({
  ChatBotContent: () => (
    <div data-testid="chat-bot-content">ChatBot Content</div>
  ),
}));

vi.mock("next/dynamic", () => ({
  default: (loader: () => Promise<unknown>) => {
    void loader();
    return function MockChatBotContent() {
      return <div data-testid="chat-bot-content">ChatBot Content</div>;
    };
  },
}));

describe("ChatBot", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    localStorage.clear();
    mockEnv.NEXT_PUBLIC_GATEWAY_HTTPS = "";
    mockEnv.NEXT_PUBLIC_GATEWAY_HTTP = "";
    mockUseAtomValue.mockReturnValue(true);
    mockUseSession.mockReturnValue({ data: null });
  });

  it("renders disabled state and opens/closes unavailable dialog", async () => {
    const user = userEvent.setup();
    mockUseAtomValue.mockReturnValue(false);

    render(<ChatBot />);

    const trigger = screen.getByRole("button", {
      name: "Chat feature coming soon - click to learn more",
    });
    expect(trigger).toHaveAttribute("title", "Feature in development");

    await user.click(trigger);
    expect(screen.getByText("Feature in Development")).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Close dialog" }));
    expect(
      screen.queryByText("Feature in Development"),
    ).not.toBeInTheDocument();
  });

  it("renders unauthenticated state when enabled with gateway but no session", async () => {
    const user = userEvent.setup();
    mockEnv.NEXT_PUBLIC_GATEWAY_HTTPS = "https://gateway.example.com";

    render(<ChatBot />);

    const trigger = screen.getByRole("button", {
      name: "Open chat - sign in required",
    });
    expect(trigger).toHaveAttribute("title", "Sign in to use chat");

    await user.click(trigger);
    expect(screen.getByText("Sign in to Chat")).toBeInTheDocument();
  });

  it("renders unavailable state when enabled without gateway", async () => {
    const user = userEvent.setup();
    mockUseSession.mockReturnValue({ data: { user: { id: "user-1" } } });

    render(<ChatBot />);

    const trigger = screen.getByRole("button", {
      name: "Open chat - feature currently unavailable",
    });
    expect(trigger).toHaveAttribute("title", "Chat feature is unavailable");

    await user.click(trigger);
    expect(screen.getByText("Chat Unavailable")).toBeInTheDocument();
  });

  it("renders ChatBotContent when enabled, gateway exists, and user is authenticated", () => {
    mockEnv.NEXT_PUBLIC_GATEWAY_HTTP = "http://gateway.local";
    mockUseSession.mockReturnValue({ data: { user: { id: "user-1" } } });

    render(<ChatBot />);

    expect(screen.getByTestId("chat-bot-content")).toBeInTheDocument();
  });

  it("reads copilot and gateway overrides from localStorage feature-flags", () => {
    localStorage.setItem(
      "feature-flags",
      JSON.stringify({ copilotEnabled: true, gatewayAvailable: true }),
    );
    mockUseAtomValue.mockReturnValue(false);
    mockUseSession.mockReturnValue({ data: { user: { id: "user-1" } } });

    render(<ChatBot />);

    expect(screen.getByTestId("chat-bot-content")).toBeInTheDocument();
  });

  it("handles copilotEnabled false and gatewayAvailable false in localStorage", () => {
    localStorage.setItem(
      "feature-flags",
      JSON.stringify({ copilotEnabled: false, gatewayAvailable: false }),
    );
    mockUseAtomValue.mockReturnValue(true);

    render(<ChatBot />);

    expect(
      screen.getByRole("button", {
        name: "Chat feature coming soon - click to learn more",
      }),
    ).toBeInTheDocument();
  });

  it("ignores invalid JSON in localStorage feature-flags", () => {
    localStorage.setItem("feature-flags", "{not-json");
    mockUseAtomValue.mockReturnValue(false);

    render(<ChatBot />);

    expect(
      screen.getByRole("button", {
        name: "Chat feature coming soon - click to learn more",
      }),
    ).toBeInTheDocument();
  });

  it("ignores localStorage feature-flags without boolean copilotEnabled", () => {
    localStorage.setItem("feature-flags", JSON.stringify({}));
    mockUseAtomValue.mockReturnValue(false);

    render(<ChatBot />);

    expect(
      screen.getByRole("button", {
        name: "Chat feature coming soon - click to learn more",
      }),
    ).toBeInTheDocument();
  });

  it("exposes openChat ref method that opens unavailable dialog when chat cannot be shown", () => {
    const ref = createRef<ChatBotRef>();
    mockUseAtomValue.mockReturnValue(false);

    render(<ChatBot ref={ref} />);

    fireEvent.keyDown(document, { key: "Tab" });
    act(() => {
      ref.current?.openChat();
    });

    expect(screen.getByText("Feature in Development")).toBeInTheDocument();
  });

  it("exposes openChat ref method that clicks chat trigger when chat can be shown", () => {
    const ref = createRef<ChatBotRef>();
    const mockTrigger = document.createElement("button");
    mockTrigger.dataset.copilotChatTrigger = "";
    const clickSpy = vi.spyOn(mockTrigger, "click");
    document.body.appendChild(mockTrigger);

    try {
      mockEnv.NEXT_PUBLIC_GATEWAY_HTTPS = "https://gateway.example.com";
      mockUseSession.mockReturnValue({ data: { user: { id: "user-1" } } });

      render(<ChatBot ref={ref} />);

      ref.current?.openChat();
      expect(clickSpy).toHaveBeenCalledTimes(1);
    } finally {
      mockTrigger.remove();
    }
  });

  it("does not throw when openChat is called with no matching trigger element", () => {
    const ref = createRef<ChatBotRef>();
    mockEnv.NEXT_PUBLIC_GATEWAY_HTTPS = "https://gateway.example.com";
    mockUseSession.mockReturnValue({ data: { user: { id: "user-1" } } });

    render(<ChatBot ref={ref} />);

    expect(() => ref.current?.openChat()).not.toThrow();
  });
});
