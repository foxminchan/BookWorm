"use client";

import { useCallback, useEffect, useReducer, useRef } from "react";

import { CopilotKitProvider, CopilotSidebar } from "@copilotkit/react-core";
import "@copilotkit/react-core/v2/styles.css";
import { A11yProvider } from "@generative-a11y/react";
import { AlertCircle, MessageCircle, RefreshCw, WifiOff } from "lucide-react";
import { match } from "ts-pattern";

import { Button } from "@workspace/ui/components/button";
import { Card, CardContent } from "@workspace/ui/components/card";
import { useOnlineStatus } from "@workspace/ui/hooks/useOnlineStatus";

import { COPILOT_RUNTIME_URL } from "@/config/app-config";
import { env } from "@/env.mjs";
import { bookwormCatalog } from "@/features/chat/a2ui/catalog";
import { copilotSidebarTheme } from "@/features/chat/copilot-theme";
import { useA2UIComponents } from "@/features/chat/hooks/useA2UIComponents";
import { useBasketActions } from "@/features/chat/hooks/useBasketActions";
import { useBasketContext } from "@/features/chat/hooks/useBasketContext";
import { useBookSearchActions } from "@/features/chat/hooks/useBookSearchActions";
import { useChatAgentState } from "@/features/chat/hooks/useChatAgentState";
import { useChatSuggestions } from "@/features/chat/hooks/useChatSuggestions";
import { useRouteDisambiguation } from "@/features/chat/hooks/useRouteDisambiguation";
import { useUserContext } from "@/features/chat/hooks/useUserContext";
import "@/styles/copilot.css";

import { CopilotKitAccessibility } from "./copilot-accessibility";

const ChatBotErrorFallback = ({ onReset }: { onReset: () => void }) => (
  <div className="flex h-full flex-col items-center justify-center gap-4 p-6">
    <div className="flex h-16 w-16 items-center justify-center rounded-full bg-red-100 dark:bg-red-950">
      <AlertCircle className="h-8 w-8 text-red-600 dark:text-red-400" />
    </div>
    <div className="text-center">
      <h3 className="mb-2 text-lg font-semibold">Something went wrong</h3>
      <p className="mb-4 text-sm text-muted-foreground">
        The chat encountered an error. Please try again.
      </p>
      <Button onClick={onReset} size="sm" className="gap-2">
        <RefreshCw className="h-4 w-4" />
        Retry
      </Button>
    </div>
  </div>
);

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

function ChatBotContentInner() {
  const [uiState, dispatch] = useReducer(chatUIReducer, {
    isOpen: false,
    hasError: false,
  });

  const triggerButtonRef = useRef<HTMLButtonElement>(null);
  const dialogRef = useRef<HTMLDialogElement>(null);
  const wasOpenRef = useRef(false);

  // Enable copilot tools, A2UI components, suggestions, and bidirectional agent state
  useChatAgentState();
  useChatSuggestions();
  useBasketContext();
  useUserContext();
  useBookSearchActions();
  useA2UIComponents();
  useRouteDisambiguation();
  const { ConfirmationDialog, liveRegion } = useBasketActions();

  const isOnline = useOnlineStatus();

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

  const handleReset = useCallback(() => {
    dispatch({ type: "RESET" });
  }, []);

  if (!uiState.isOpen) {
    return (
      <>
        {/* Keep confirmation dialog and live region mounted for WebMCP calls when chat is closed */}
        <ConfirmationDialog />
        {liveRegion}
        <Button
          ref={triggerButtonRef}
          onClick={() => dispatch({ type: "OPEN" })}
          size="icon"
          className="fixed right-6 bottom-6 z-50 hidden size-12 rounded-full shadow-lg transition-transform duration-200 hover:scale-110 motion-reduce:transition-none md:flex"
          aria-label="Open BookWorm Literary Guide chat"
          aria-haspopup="dialog"
          data-copilot-chat-trigger
        >
          <MessageCircle className="size-6" aria-hidden="true" />
        </Button>
      </>
    );
  }

  return (
    <dialog
      ref={dialogRef}
      className="fixed inset-0 z-50 m-0 h-auto w-auto max-w-none border-none bg-transparent p-0 md:block"
      open
      aria-label="BookWorm Literary Guide Chat"
    >
      {/* Render confirmation dialog for basket actions */}
      <ConfirmationDialog />
      {/* Live region for basket announcements */}
      {liveRegion}

      {/* Offline indicator */}
      {!isOnline && (
        <output
          className="copilot-offline-badge"
          aria-live="polite"
          aria-label="You are offline"
        >
          <WifiOff className="size-3" />
          <span>Offline</span>
        </output>
      )}

      {uiState.hasError ? (
        <div className="fixed inset-0 flex items-center justify-center bg-black/20 backdrop-blur-sm">
          <Card className="m-6 w-full max-w-md">
            <CardContent className="p-6">
              <ChatBotErrorFallback onReset={handleReset} />
            </CardContent>
          </Card>
        </div>
      ) : (
        <CopilotSidebar
          {...copilotSidebarTheme}
          agentId={env.NEXT_PUBLIC_COPILOT_AGENT_NAME}
          labels={{
            modalHeaderTitle: "BookWorm Literary Guide",
            welcomeMessageText:
              "Hi! I'm your literary assistant. I can help you find books, manage your basket, and answer questions about our collection. What would you like to explore today?",
            chatInputPlaceholder:
              "Ask about books, search for titles, or manage your basket...",
          }}
          defaultOpen={uiState.isOpen}
        />
      )}
    </dialog>
  );
}

export function ChatBotContent() {
  return (
    <CopilotKitProvider
      runtimeUrl={COPILOT_RUNTIME_URL}
      agentId={env.NEXT_PUBLIC_COPILOT_AGENT_NAME}
      injectStyles={false}
      generativeUI={{ ui: bookwormCatalog }}
    >
      <A11yProvider>
        <CopilotKitAccessibility agentId={env.NEXT_PUBLIC_COPILOT_AGENT_NAME} />
        <ChatBotContentInner />
      </A11yProvider>
    </CopilotKitProvider>
  );
}
