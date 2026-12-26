import { createRef } from "react";

import { act, fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { createStore, Provider } from "jotai";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { isCopilotEnabledAtom } from "@/atoms/feature-flags-atom";
import { ChatBot, type ChatBotRef } from "@/features/chat/chat-bot";

const mockUseSession = vi.hoisted(() => vi.fn());
const mockEnv = vi.hoisted(() => ({
  NEXT_PUBLIC_GATEWAY_HTTPS: "",
  NEXT_PUBLIC_GATEWAY_HTTP: "",
  NEXT_PUBLIC_COPILOT_ENABLED: true,
}));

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

function renderChatBot(
  options: { copilotEnabled?: boolean; ref?: React.Ref<ChatBotRef> } = {},
) {
  const { copilotEnabled = true, ref } = options;
  const store = createStore();
  store.set(isCopilotEnabledAtom, copilotEnabled);
  return render(
    <Provider store={store}>
      <ChatBot ref={ref} />
    </Provider>,
  );
}

describe("ChatBot", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    localStorage.clear();
    mockEnv.NEXT_PUBLIC_GATEWAY_HTTPS = "";
    mockEnv.NEXT_PUBLIC_GATEWAY_HTTP = "";
    mockUseSession.mockReturnValue({ data: null });
  });

  it("renders disabled state and opens/closes unavailable dialog", async () => {
    const user = userEvent.setup();

    renderChatBot({ copilotEnabled: false });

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

    renderChatBot();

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

    renderChatBot();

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

    renderChatBot();

    expect(screen.getByTestId("chat-bot-content")).toBeInTheDocument();
  });

  it("reads copilot and gateway overrides from localStorage feature-flags", () => {
    localStorage.setItem(
      "feature-flags",
      JSON.stringify({ copilotEnabled: true, gatewayAvailable: true }),
    );
    mockUseSession.mockReturnValue({ data: { user: { id: "user-1" } } });

    renderChatBot({ copilotEnabled: false });

    expect(screen.getByTestId("chat-bot-content")).toBeInTheDocument();
  });

  it("handles copilotEnabled false and gatewayAvailable false in localStorage", () => {
    localStorage.setItem(
      "feature-flags",
      JSON.stringify({ copilotEnabled: false, gatewayAvailable: false }),
    );

    renderChatBot({ copilotEnabled: true });

    expect(
      screen.getByRole("button", {
        name: "Chat feature coming soon - click to learn more",
      }),
    ).toBeInTheDocument();
  });

  it("ignores invalid JSON in localStorage feature-flags", () => {
    localStorage.setItem("feature-flags", "{not-json");

    renderChatBot({ copilotEnabled: false });

    expect(
      screen.getByRole("button", {
        name: "Chat feature coming soon - click to learn more",
      }),
    ).toBeInTheDocument();
  });

  it("ignores localStorage feature-flags without boolean copilotEnabled", () => {
    localStorage.setItem("feature-flags", JSON.stringify({}));

    renderChatBot({ copilotEnabled: false });

    expect(
      screen.getByRole("button", {
        name: "Chat feature coming soon - click to learn more",
      }),
    ).toBeInTheDocument();
  });

  it("exposes openChat ref method that opens unavailable dialog when chat cannot be shown", () => {
    const ref = createRef<ChatBotRef>();

    renderChatBot({ copilotEnabled: false, ref });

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

      renderChatBot({ ref });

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

    renderChatBot({ ref });

    expect(() => ref.current?.openChat()).not.toThrow();
  });
});
