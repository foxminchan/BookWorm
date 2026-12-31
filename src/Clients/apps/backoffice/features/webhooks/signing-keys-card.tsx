"use client";

import { useState } from "react";

import { Check, Copy, KeyRound } from "lucide-react";
import { toast } from "sonner";

import useWebhookSigningKeys from "@workspace/api-hooks/ordering/webhooks/useWebhookSigningKeys";
import { Badge } from "@workspace/ui/components/badge";
import { Button } from "@workspace/ui/components/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@workspace/ui/components/card";
import { Skeleton } from "@workspace/ui/components/skeleton";

export function SigningKeysCard() {
  const { data, isLoading, isError } = useWebhookSigningKeys();
  const [copiedKey, setCopiedKey] = useState<string | null>(null);

  async function handleCopy(publicKey: string) {
    try {
      await navigator.clipboard.writeText(publicKey);
      setCopiedKey(publicKey);
      toast.success("Public signing key copied to clipboard");
      setTimeout(() => setCopiedKey(null), 2000);
    } catch {
      toast.error("Failed to copy public signing key");
    }
  }

  if (isError) {
    return null;
  }

  return (
    <Card>
      <CardHeader className="pb-3">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <CardTitle className="flex items-center gap-2 text-base">
              <KeyRound className="size-4" aria-hidden="true" />
              Public Signing Keys
            </CardTitle>
            <CardDescription>
              Active Ed25519 (<code>whpk_</code>) public keys ordered newest
              first for verifying Standard Webhooks <code>v2a</code> signatures.
            </CardDescription>
          </div>
          {data ? (
            <div className="flex flex-wrap items-center gap-2">
              <Badge variant="outline">{data.signingMode}</Badge>
              {data.signatureVersions ? (
                <Badge variant="secondary" className="font-mono">
                  {data.signatureVersions}
                </Badge>
              ) : null}
              {data.keyId ? (
                <Badge variant="outline" className="font-mono">
                  {data.keyId}
                </Badge>
              ) : null}
            </div>
          ) : null}
        </div>
      </CardHeader>
      <CardContent>
        {isLoading ? (
          <Skeleton className="h-9 w-full" />
        ) : data && data.publicKeys.length > 0 ? (
          <ul className="space-y-2">
            {data.publicKeys.map((publicKey, index) => (
              <li
                key={publicKey}
                className="flex items-center gap-2 rounded-md border px-3 py-2"
              >
                <span className="flex-1 truncate font-mono text-xs">
                  {publicKey}
                </span>
                {index === 0 ? (
                  <Badge variant="default" className="shrink-0">
                    Current
                  </Badge>
                ) : (
                  <Badge variant="outline" className="shrink-0">
                    Previous
                  </Badge>
                )}
                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  className="size-7 shrink-0"
                  onClick={() => handleCopy(publicKey)}
                  aria-label={`Copy public signing key ${index + 1}`}
                >
                  {copiedKey === publicKey ? (
                    <Check className="size-3.5" aria-hidden="true" />
                  ) : (
                    <Copy className="size-3.5" aria-hidden="true" />
                  )}
                </Button>
              </li>
            ))}
          </ul>
        ) : (
          <p className="text-sm text-muted-foreground">
            No asymmetric Ed25519 keys are currently configured. Outbound
            deliveries use per-subscription HMAC-SHA256 (<code>v1</code>)
            secrets only.
          </p>
        )}
      </CardContent>
    </Card>
  );
}
