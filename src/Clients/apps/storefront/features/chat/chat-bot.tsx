"use client";

import { type Ref, useEffect, useImperativeHandle, useState } from "react";

import dynamic from "next/dynamic";

import { useAtomValue } from "jotai";
import { MessageCircle } from "lucide-react";
import { match } from "ts-pattern";

import { useSession } from "@workspace/storefront-shell/auth-client";
import { Button } from "@workspace/ui/components/button";

import { isCopilotEnabledAtom } from "@/atoms/feature-flags-atom";
import { env } from "@/env.mjs";

import {
  UnavailableChatDialog,
  type UnavailableReason,
} from "./unavailable-chat-dialog";

const ChatBotContent = dynamic(
  () => import("./chat-bot-content").then((m) => m.ChatBotContent),
  { ssr: false },
);

export type ChatBotRef = {
  openChat: () => void;
};

export function ChatBot({ ref }: Readonly<{ ref?: Ref<ChatBotRef> }>) {
  const isCopilotEnabledAtomValue = useAtomValue(isCopilotEnabledAtom);
  const { data: session } = useSession();
  const isAuthenticated = !!session?.user;
  const [isMounted, setIsMounted] = useState(false);
  const [copilotOverride, setCopilotOverride] = useState<boolean | null>(null);
  const [hasFeatureGatewayOverride, setHasFeatureGatewayOverride] =
    useState(false);

  useEffect(() => {
    setIsMounted(true);
    try {
      const storedFlags = localStorage.getItem("feature-flags");
      if (storedFlags) {
        const parsed = JSON.parse(storedFlags) as {
          copilotEnabled?: boolean;
          gatewayAvailable?: boolean;
        };
        if (typeof parsed.copilotEnabled === "boolean") {
          setCopilotOverride(parsed.copilotEnabled);
        }
        setHasFeatureGatewayOverride(
          Boolean(parsed.copilotEnabled && parsed.gatewayAvailable !== false),
        );
      }
    } catch {
      // Ignore invalid localStorage feature-flags
    }
  }, [isCopilotEnabledAtomValue]);

  const isCopilotEnabled = copilotOverride ?? isCopilotEnabledAtomValue;

  const hasGateway = Boolean(
    env.NEXT_PUBLIC_GATEWAY_HTTPS ||
    env.NEXT_PUBLIC_GATEWAY_HTTP ||
    process.env.NODE_ENV === "production" ||
    hasFeatureGatewayOverride,
  );
  const [isUnavailableChatOpen, setIsUnavailableChatOpen] = useState(false);

  const isFeatureDisabled = !isCopilotEnabled;
  const canShowChat = isCopilotEnabled && hasGateway && isAuthenticated;
  let unavailableReason: UnavailableReason = "unavailable";
  if (isFeatureDisabled) {
    unavailableReason = "disabled";
  } else if (hasGateway && !isAuthenticated) {
    unavailableReason = "unauthenticated";
  }

  useImperativeHandle(ref, () => ({
    openChat: () => {
      if (canShowChat) {
        const chatButton = document.querySelector(
          "[data-copilot-chat-trigger]",
        );
        if (chatButton instanceof HTMLElement) {
          chatButton.click();
        }
      } else {
        setIsUnavailableChatOpen(true);
      }
    },
  }));

  if (!isMounted) {
    return null;
  }

  if (canShowChat) {
    return <ChatBotContent />;
  }

  return (
    <>
      <Button
        onClick={() => setIsUnavailableChatOpen(true)}
        size="icon"
        className="fixed right-6 bottom-6 z-50 hidden size-12 rounded-full shadow-lg transition-transform duration-200 hover:scale-110 motion-reduce:transition-none md:flex"
        aria-label={match(unavailableReason)
          .with(
            "disabled",
            () => "Chat feature coming soon - click to learn more",
          )
          .with("unauthenticated", () => "Open chat - sign in required")
          .with(
            "unavailable",
            () => "Open chat - feature currently unavailable",
          )
          .exhaustive()}
        title={match(unavailableReason)
          .with("disabled", () => "Feature in development")
          .with("unauthenticated", () => "Sign in to use chat")
          .with("unavailable", () => "Chat feature is unavailable")
          .exhaustive()}
      >
        <MessageCircle className="size-6" />
      </Button>
      <UnavailableChatDialog
        isOpen={isUnavailableChatOpen}
        onClose={() => setIsUnavailableChatOpen(false)}
        reason={unavailableReason}
      />
    </>
  );
}
