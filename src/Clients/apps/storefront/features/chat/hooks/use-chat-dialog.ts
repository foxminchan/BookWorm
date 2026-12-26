import { useCallback, useEffect, useReducer, useRef } from "react";

import { match } from "ts-pattern";

type ChatUIState = {
  isOpen: boolean;
  hasError: boolean;
  error?: Error;
};

type ChatUIAction =
  { type: "OPEN" } | { type: "SET_ERROR"; error: Error } | { type: "RESET" };

function chatUIReducer(state: ChatUIState, action: ChatUIAction): ChatUIState {
  return match(action)
    .with({ type: "OPEN" }, () => ({
      ...state,
      isOpen: true,
      hasError: false,
    }))
    .with({ type: "SET_ERROR" }, ({ error }) => ({
      ...state,
      hasError: true,
      error,
    }))
    .with({ type: "RESET" }, () => ({
      ...state,
      hasError: false,
      error: undefined,
      isOpen: false,
    }))
    .exhaustive();
}

export function useChatDialog() {
  const [uiState, dispatch] = useReducer(chatUIReducer, {
    isOpen: false,
    hasError: false,
  });

  const triggerButtonRef = useRef<HTMLButtonElement>(null);
  const dialogRef = useRef<HTMLDialogElement>(null);
  const wasOpenRef = useRef(false);

  // Focus management: return focus to trigger button only when dialog transitions open -> closed
  useEffect(() => {
    if (wasOpenRef.current && !uiState.isOpen && triggerButtonRef.current) {
      triggerButtonRef.current.focus();
    }
    wasOpenRef.current = uiState.isOpen;
  }, [uiState.isOpen]);

  // Focus trap: keep focus within dialog when open
  useEffect(() => {
    if (!uiState.isOpen) return;

    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        dispatch({ type: "RESET" });
        return;
      }
      if (e.key === "Tab") {
        const dialog = dialogRef.current;
        if (!dialog) return;

        const focusableElements = dialog.querySelectorAll(
          'button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])',
        );
        const firstElement = focusableElements[0] as HTMLElement;
        const lastElement = focusableElements[
          focusableElements.length - 1
        ] as HTMLElement;

        if (e.shiftKey) {
          if (document.activeElement === firstElement) {
            e.preventDefault();
            lastElement?.focus();
          }
        } else if (document.activeElement === lastElement) {
          e.preventDefault();
          firstElement?.focus();
        }
      }
    };

    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, [uiState.isOpen]);

  useEffect(() => {
    const handleError = (event: ErrorEvent) => {
      if (
        event.message.includes("copilot") ||
        event.message.includes("agent")
      ) {
        dispatch({ type: "SET_ERROR", error: event.error });
        event.preventDefault();
      }
    };

    globalThis.addEventListener("error", handleError);
    return () => globalThis.removeEventListener("error", handleError);
  }, []);

  const handleOpen = useCallback(() => {
    dispatch({ type: "OPEN" });
  }, []);

  const handleReset = useCallback(() => {
    dispatch({ type: "RESET" });
  }, []);

  return {
    uiState,
    triggerButtonRef,
    dialogRef,
    handleOpen,
    handleReset,
  };
}
