"use client";

import { useState } from "react";

import { Check, Copy, KeyRound } from "lucide-react";
import { toast } from "sonner";

import {
  Alert,
  AlertDescription,
  AlertTitle,
} from "@workspace/ui/components/alert";
import { Button } from "@workspace/ui/components/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@workspace/ui/components/dialog";
import { Input } from "@workspace/ui/components/input";
import { Label } from "@workspace/ui/components/label";

type SecretRevealDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  signingSecret: string;
  previousSecretExpiresAt?: string | null;
};

export function SecretRevealDialog({
  open,
  onOpenChange,
  title,
  signingSecret,
  previousSecretExpiresAt,
}: Readonly<SecretRevealDialogProps>) {
  const [copied, setCopied] = useState(false);

  async function handleCopy() {
    try {
      await navigator.clipboard.writeText(signingSecret);
      setCopied(true);
      toast.success("Signing secret copied to clipboard");
      setTimeout(() => setCopied(false), 2000);
    } catch {
      toast.error("Failed to copy signing secret");
    }
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <KeyRound className="size-4" aria-hidden="true" />
            {title}
          </DialogTitle>
          <DialogDescription>
            Store this signing secret securely. It will not be shown again after
            you close this dialog.
          </DialogDescription>
        </DialogHeader>

        <Alert>
          <AlertTitle>One-time reveal</AlertTitle>
          <AlertDescription>
            {
              "Use this secret with Standard Webhooks HMAC-SHA256 verification ("
            }
            <code>webhook-id</code>
            {", "}
            <code>webhook-timestamp</code>
            {", "}
            <code>webhook-signature</code>
            {")."}
            {previousSecretExpiresAt
              ? ` Your previous secret remains valid until ${new Date(previousSecretExpiresAt).toLocaleString()}.`
              : null}
          </AlertDescription>
        </Alert>

        <div className="space-y-2">
          <Label htmlFor="webhook-signing-secret">Signing Secret</Label>
          <div className="flex items-center gap-2">
            <Input
              id="webhook-signing-secret"
              value={signingSecret}
              readOnly
              className="font-mono text-xs"
            />
            <Button
              type="button"
              variant="outline"
              size="icon"
              onClick={handleCopy}
              aria-label="Copy signing secret"
            >
              {copied ? (
                <Check className="size-4" aria-hidden="true" />
              ) : (
                <Copy className="size-4" aria-hidden="true" />
              )}
            </Button>
          </div>
        </div>

        <DialogFooter>
          <Button type="button" onClick={() => onOpenChange(false)}>
            Done
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
