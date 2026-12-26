"use client";

import { useEffect } from "react";

import Link from "next/link";

import { AlertCircle, LogIn, MessageCircle, X } from "lucide-react";
import { match } from "ts-pattern";

import { Button } from "@workspace/ui/components/button";
import { Card, CardContent, CardHeader } from "@workspace/ui/components/card";

export type UnavailableReason = "disabled" | "unauthenticated" | "unavailable";

type UnavailableChatDialogProps = Readonly<{
  isOpen: boolean;
  onClose: () => void;
  reason?: UnavailableReason;
}>;

export function UnavailableChatDialog({
  isOpen,
  onClose,
  reason = "unavailable",
}: UnavailableChatDialogProps) {
  useEffect(() => {
    if (!isOpen) return;

    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        onClose();
      }
    };

    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, [isOpen, onClose]);

  if (!isOpen) {
    return null;
  }

  const isFeatureDisabled = reason === "disabled";
  const isUnauthenticated = reason === "unauthenticated";

  const subtitle = match(reason)
    .with("disabled", () => "Coming Soon")
    .with("unauthenticated", () => "Sign in required")
    .with("unavailable", () => "Chat unavailable")
    .exhaustive();

  const heading = match(reason)
    .with("disabled", () => "Feature in Development")
    .with("unauthenticated", () => "Sign in to Chat")
    .with("unavailable", () => "Chat Unavailable")
    .exhaustive();

  const description = match(reason)
    .with(
      "disabled",
      () =>
        "Our AI chat assistant is currently under development and will be available soon. Stay tuned!",
    )
    .with(
      "unauthenticated",
      () =>
        "Please sign in to your account to chat with our AI literary assistant.",
    )
    .with(
      "unavailable",
      () =>
        "The chat feature is currently unavailable. Please try again later.",
    )
    .exhaustive();

  return (
    <dialog
      className="fixed inset-0 z-50 m-0 hidden h-auto w-auto max-w-none items-end justify-end border-none bg-transparent p-6 md:flex"
      open
      aria-labelledby="chat-unavailable-title"
    >
      <button
        type="button"
        className="fixed inset-0 cursor-default border-none bg-black/20 backdrop-blur-sm"
        onClick={onClose}
        aria-label="Close chat dialog"
      />
      <Card className="relative z-10 flex h-150 w-96 animate-in flex-col overflow-hidden rounded-2xl border-secondary/30 shadow-2xl duration-200 fade-in slide-in-from-bottom-4 motion-reduce:animate-none sm:w-105">
        <CardHeader className="flex flex-row items-center justify-between gap-3 border-b border-primary-foreground/10 bg-primary p-6 text-primary-foreground">
          <div className="flex items-center gap-3">
            <div className="flex size-10 items-center justify-center rounded-full bg-primary-foreground/20">
              <MessageCircle className="size-5" />
            </div>
            <div>
              <h2 id="chat-unavailable-title" className="font-semibold">
                BookWorm Literary Guide
              </h2>
              <p className="text-xs opacity-90">{subtitle}</p>
            </div>
          </div>
          <Button
            variant="ghost"
            size="icon"
            onClick={onClose}
            className="size-8 rounded-full hover:bg-primary-foreground/20"
            aria-label="Close dialog"
          >
            <X className="size-5" />
          </Button>
        </CardHeader>

        <CardContent className="flex flex-1 flex-col items-center justify-center gap-4 p-6">
          <div className="flex size-16 items-center justify-center rounded-full bg-orange-100 dark:bg-orange-950">
            {isUnauthenticated ? (
              <LogIn className="size-8 text-orange-600 dark:text-orange-400" />
            ) : (
              <AlertCircle className="size-8 text-orange-600 dark:text-orange-400" />
            )}
          </div>
          <div className="text-center">
            <h3 className="mb-2 text-lg font-semibold text-balance">
              {heading}
            </h3>
            <p className="text-sm text-pretty text-muted-foreground">
              {description}
            </p>
            {isUnauthenticated && !isFeatureDisabled && (
              <Button
                render={
                  <Link href="/login">
                    <LogIn className="size-4" />
                    Sign In
                  </Link>
                }
                nativeButton={false}
                size="sm"
                className="mt-4 gap-2"
              />
            )}
          </div>
        </CardContent>
      </Card>
    </dialog>
  );
}
