"use client";

import { Loader2 } from "lucide-react";

import { useLogout } from "@workspace/storefront-shell/hooks/useLogout";
import { Button } from "@workspace/ui/components/button";

export default function LogoutButton() {
  const { logout, isLoggingOut } = useLogout();

  return (
    <Button
      onClick={logout}
      disabled={isLoggingOut}
      className="h-12 w-full justify-center gap-2 border border-border/40 bg-transparent font-medium text-foreground hover:bg-secondary/20"
    >
      {isLoggingOut ? (
        <>
          <Loader2 className="size-4 animate-spin" />
          Logging out...
        </>
      ) : (
        "Logout"
      )}
    </Button>
  );
}
