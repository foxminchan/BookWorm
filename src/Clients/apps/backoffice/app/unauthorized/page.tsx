"use client";

import { ShieldAlert } from "lucide-react";

import { Button } from "@workspace/ui/components/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@workspace/ui/components/card";

import { useLogout } from "@/hooks/useLogout";

export default function UnauthorizedPage() {
  const { logout, isLoggingOut } = useLogout();

  return (
    <div className="bg-background flex h-dvh items-center justify-center p-4">
      <Card className="border-muted/50 w-full max-w-md shadow-lg" role="alert">
        <CardHeader className="items-center text-center">
          <div className="bg-destructive/10 text-destructive mb-2 flex size-12 items-center justify-center rounded-full">
            <ShieldAlert className="size-6" aria-hidden="true" />
          </div>
          <CardTitle className="text-xl">Access Denied</CardTitle>
          <CardDescription>
            Your account does not have administrator or business user
            permissions to access BookWorm Backoffice.
          </CardDescription>
        </CardHeader>
        <CardContent className="flex justify-center">
          <Button
            type="button"
            variant="outline"
            disabled={isLoggingOut}
            onClick={() => void logout()}
          >
            {isLoggingOut ? "Signing out..." : "Sign out"}
          </Button>
        </CardContent>
      </Card>
    </div>
  );
}
