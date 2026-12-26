import { useAgent } from "@copilotkit/react-core";
import { renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { useChatAgentState } from "@/features/chat/hooks/useChatAgentState";

const mockSetState = vi.fn();

vi.mock("@copilotkit/react-core", () => ({
  useAgent: vi.fn(() => ({
    agent: {
      state: {
        searchQuery: "initial",
        searchResults: [],
        lastAction: "start",
        conversationContext: "context",
      },
      setState: mockSetState,
      isRunning: true,
      threadId: "thread-123",
    },
  })),
}));

vi.mock("@/env.mjs", () => ({
  env: {
    NEXT_PUBLIC_COPILOT_AGENT_NAME: "test-agent",
  },
}));

describe("useChatAgentState", () => {
  it("returns agent state and metadata", () => {
    const { result } = renderHook(() => useChatAgentState());

    expect(result.current.state.searchQuery).toBe("initial");
    expect(result.current.isAgentRunning).toBe(true);
    expect(result.current.threadId).toBe("thread-123");

    result.current.setState({ searchQuery: "updated" });
    expect(mockSetState).toHaveBeenCalledWith({ searchQuery: "updated" });
  });

  it("returns empty default state when agent state is undefined", () => {
    vi.mocked(useAgent).mockReturnValueOnce({
      agent: {
        state: undefined,
        setState: mockSetState,
        isRunning: false,
        threadId: "thread-456",
      },
    } as never);

    const { result } = renderHook(() => useChatAgentState());

    expect(result.current.state).toEqual({
      searchQuery: undefined,
      searchResults: undefined,
      lastAction: undefined,
      conversationContext: undefined,
    });
    expect(result.current.isAgentRunning).toBe(false);
    expect(result.current.threadId).toBe("thread-456");
  });
});
