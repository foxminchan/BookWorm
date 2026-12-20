"use client";

import { Monitor } from "lucide-react";

import { useMediaQuery } from "@workspace/ui/hooks/useMediaQuery";

const MOBILE_BREAKPOINT = 1024;

export function MobileBlocker({
  children,
}: Readonly<{ children: React.ReactNode }>) {
  const isMobile = useMediaQuery(`(max-width: ${MOBILE_BREAKPOINT - 1}px)`);

  if (isMobile) {
    return (
      <div className="flex h-dvh items-center justify-center bg-background p-6">
        <div className="max-w-md text-center">
          <div className="mb-6 flex justify-center">
            <div className="rounded-full bg-primary/10 p-4">
              <Monitor className="size-12 text-primary" />
            </div>
          </div>
          <h1 className="mb-3 text-2xl font-bold text-balance text-foreground">
            Desktop Only
          </h1>
          <p className="mb-2 text-pretty text-muted-foreground">
            The Admin Portal is only available on desktop devices.
          </p>
          <p className="text-sm text-pretty text-muted-foreground/70">
            Please access this portal from a device with a screen width of at
            least {MOBILE_BREAKPOINT}px for the best experience.
          </p>
        </div>
      </div>
    );
  }

  return children;
}
