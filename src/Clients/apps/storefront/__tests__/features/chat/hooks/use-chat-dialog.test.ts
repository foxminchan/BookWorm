import { act, fireEvent, renderHook } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { useChatDialog } from "@/features/chat/hooks/use-chat-dialog";

describe("useChatDialog", () => {
  it("ignores Tab key when dialogRef is not attached", () => {
    const { result } = renderHook(() => useChatDialog());

    act(() => {
      result.current.handleOpen();
    });

    expect(result.current.uiState.isOpen).toBe(true);
    expect(result.current.dialogRef.current).toBeNull();

    const event = new KeyboardEvent("keydown", {
      key: "Tab",
      cancelable: true,
    });
    fireEvent(document, event);

    expect(event.defaultPrevented).toBe(false);
    expect(result.current.uiState.isOpen).toBe(true);
  });

  it("resets state via handleReset", () => {
    const { result } = renderHook(() => useChatDialog());

    act(() => {
      result.current.handleOpen();
    });
    expect(result.current.uiState.isOpen).toBe(true);

    act(() => {
      result.current.handleReset();
    });
    expect(result.current.uiState.isOpen).toBe(false);
    expect(result.current.uiState.hasError).toBe(false);
  });
});
