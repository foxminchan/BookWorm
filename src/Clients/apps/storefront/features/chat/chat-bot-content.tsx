"use client";

import { CopilotKitProvider, CopilotSidebar } from "@copilotkit/react-core";
import "@copilotkit/react-core/v2/styles.css";
import { A11yProvider } from "@generative-a11y/react";
import { MessageCircle, WifiOff } from "lucide-react";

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

import { ChatBotErrorFallback } from "./chat-bot-error-fallback";
import { CopilotKitAccessibility } from "./copilot-accessibility";
import { useChatDialog } from "./hooks/use-chat-dialog";

function ChatBotContentInner() {
  const { uiState, triggerButtonRef, dialogRef, handleOpen, handleReset } =
    useChatDialog();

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

  if (!uiState.isOpen) {
    return (
      <>
        {/* Keep confirmation dialog and live region mounted for WebMCP calls when chat is closed */}
        <ConfirmationDialog />
        {liveRegion}
        <Button
          ref={triggerButtonRef}
          onClick={handleOpen}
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
