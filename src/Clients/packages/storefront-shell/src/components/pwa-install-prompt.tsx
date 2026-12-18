"use client";

import { useCallback, useEffect, useState, useSyncExternalStore } from "react";

import { Download, Share, X } from "lucide-react";

import { Button } from "@workspace/ui/components/button";

const DISMISS_STORAGE_KEY = "bookworm-pwa-install-dismissed";

interface BeforeInstallPromptEvent extends Event {
  readonly platforms: readonly string[];
  readonly userChoice: Promise<{
    outcome: "accepted" | "dismissed";
    platform: string;
  }>;
  prompt(): Promise<void>;
}

type InstallEnvironment = "hidden" | "ios" | "default";

function isStandaloneMode(): boolean {
  if (typeof window === "undefined") {
    return true;
  }

  const nav = window.navigator as Navigator & { standalone?: boolean };
  return (
    window.matchMedia("(display-mode: standalone)").matches ||
    nav.standalone === true
  );
}

function isIosSafari(): boolean {
  const win = window as Window & { MSStream?: unknown };
  const ua = window.navigator.userAgent;
  const isIosDevice = /iPad|iPhone|iPod/i.test(ua) && !win.MSStream;
  const isSafari = /Safari/i.test(ua) && !/CriOS|FxiOS|EdgiOS|OPiOS/i.test(ua);
  return isIosDevice && isSafari;
}

function readDismissed(): boolean {
  try {
    return window.localStorage.getItem(DISMISS_STORAGE_KEY) === "1";
  } catch {
    return false;
  }
}

function getClientEnvironment(): InstallEnvironment {
  if (isStandaloneMode() || readDismissed()) {
    return "hidden";
  }
  return isIosSafari() ? "ios" : "default";
}

function getServerEnvironment(): InstallEnvironment {
  return "hidden";
}

function subscribeEnvironment(onStoreChange: () => void): () => void {
  const mediaQuery = window.matchMedia("(display-mode: standalone)");
  const handleStorage = (event: StorageEvent) => {
    if (event.key === DISMISS_STORAGE_KEY || event.key === null) {
      onStoreChange();
    }
  };

  mediaQuery.addEventListener("change", onStoreChange);
  window.addEventListener("storage", handleStorage);

  return () => {
    mediaQuery.removeEventListener("change", onStoreChange);
    window.removeEventListener("storage", handleStorage);
  };
}

export function PwaInstallPrompt() {
  const environment = useSyncExternalStore(
    subscribeEnvironment,
    getClientEnvironment,
    getServerEnvironment,
  );
  const [deferredPrompt, setDeferredPrompt] =
    useState<BeforeInstallPromptEvent | null>(null);
  const [isDismissed, setIsDismissed] = useState(false);

  useEffect(() => {
    if (environment !== "default") {
      return;
    }

    const handleBeforeInstallPrompt = (event: Event) => {
      event.preventDefault();
      setDeferredPrompt(event as BeforeInstallPromptEvent);
    };

    const handleAppInstalled = () => {
      setDeferredPrompt(null);
      setIsDismissed(true);
    };

    window.addEventListener("beforeinstallprompt", handleBeforeInstallPrompt);
    window.addEventListener("appinstalled", handleAppInstalled);

    return () => {
      window.removeEventListener(
        "beforeinstallprompt",
        handleBeforeInstallPrompt,
      );
      window.removeEventListener("appinstalled", handleAppInstalled);
    };
  }, [environment]);

  const handleDismiss = useCallback(() => {
    try {
      window.localStorage.setItem(DISMISS_STORAGE_KEY, "1");
    } catch {
      // Ignore storage failures in restricted browsing modes.
    }
    setDeferredPrompt(null);
    setIsDismissed(true);
  }, []);

  const handleInstall = useCallback(async () => {
    if (!deferredPrompt) {
      return;
    }

    await deferredPrompt.prompt();
    const { outcome } = await deferredPrompt.userChoice;
    setDeferredPrompt(null);
    if (outcome === "accepted") {
      setIsDismissed(true);
    }
  }, [deferredPrompt]);

  if (isDismissed || environment === "hidden") {
    return null;
  }

  const showNativePrompt = environment === "default" && deferredPrompt !== null;
  const showIosHint = environment === "ios";

  if (!showNativePrompt && !showIosHint) {
    return null;
  }

  return (
    <aside
      aria-label="Install BookWorm app"
      className="bg-background fixed right-3 bottom-[calc(4.5rem+env(safe-area-inset-bottom))] left-3 z-40 flex items-center justify-between gap-3 rounded-xl border p-3 shadow-lg md:right-auto md:bottom-4 md:left-4 md:max-w-sm"
    >
      <div className="min-w-0 flex-1 text-sm">
        <p className="text-foreground font-medium">Install BookWorm</p>
        {showNativePrompt ? (
          <p className="text-muted-foreground text-xs">
            Add to your home screen for faster access.
          </p>
        ) : (
          <p className="text-muted-foreground text-xs">
            Tap{" "}
            <Share
              className="mx-0.5 inline size-3.5 align-text-bottom"
              aria-hidden="true"
            />
            <span className="sr-only">Share</span> then{" "}
            <span className="text-foreground font-medium">
              Add to Home Screen
            </span>
            .
          </p>
        )}
      </div>
      <div className="flex shrink-0 items-center gap-1">
        {showNativePrompt && (
          <Button
            type="button"
            size="sm"
            className="gap-1.5"
            onClick={() => void handleInstall()}
          >
            <Download className="size-3.5" aria-hidden="true" />
            Install
          </Button>
        )}
        <Button
          type="button"
          variant="ghost"
          size="icon-sm"
          onClick={handleDismiss}
          aria-label="Dismiss install prompt"
        >
          <X className="size-4" aria-hidden="true" />
        </Button>
      </div>
    </aside>
  );
}
