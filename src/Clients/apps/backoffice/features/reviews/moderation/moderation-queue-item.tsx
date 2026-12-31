"use client";

import { Check, Star, X } from "lucide-react";

import type { Feedback, ModerationStatus } from "@workspace/types/rating";
import { Badge } from "@workspace/ui/components/badge";
import { Button } from "@workspace/ui/components/button";

function getCustomerName(feedback: Feedback): string {
  const fullName = [feedback.firstName, feedback.lastName]
    .filter(Boolean)
    .join(" ");
  return fullName || "Anonymous";
}

type ModerationQueueItemProps = Readonly<{
  feedback: Feedback;
  fallbackStatus: Extract<ModerationStatus, "Flagged" | "Pending">;
  isBusy: boolean;
  onApprove: (feedback: Feedback) => void;
  onReject: (feedback: Feedback) => void;
}>;

export function ModerationQueueItem({
  feedback,
  fallbackStatus,
  isBusy,
  onApprove,
  onReject,
}: ModerationQueueItemProps) {
  const customerName = getCustomerName(feedback);

  return (
    <li className="flex flex-col gap-3 py-4 sm:flex-row sm:items-start sm:justify-between">
      <div className="space-y-1.5">
        <div className="flex flex-wrap items-center gap-2">
          <span className="font-medium">{customerName}</span>
          <span className="flex items-center gap-1 text-sm text-muted-foreground">
            <Star className="h-3.5 w-3.5 fill-yellow-400 text-yellow-400" />
            {feedback.rating.toFixed(1)}
          </span>
          <Badge variant="outline" className="text-xs">
            {feedback.moderationStatus ?? fallbackStatus}
          </Badge>
        </div>
        <p className="text-sm text-foreground">
          {feedback.comment ?? "No comment"}
        </p>
        {feedback.moderationReason ? (
          <p className="text-xs text-muted-foreground">
            Reason: {feedback.moderationReason}
          </p>
        ) : null}
      </div>
      <div className="flex shrink-0 items-center gap-2">
        <Button
          variant="outline"
          size="sm"
          disabled={isBusy}
          onClick={() => onApprove(feedback)}
          aria-label={`Approve review from ${customerName}`}
        >
          <Check className="mr-1 h-4 w-4" />
          Approve
        </Button>
        <Button
          variant="destructive"
          size="sm"
          disabled={isBusy}
          onClick={() => onReject(feedback)}
          aria-label={`Reject review from ${customerName}`}
        >
          <X className="mr-1 h-4 w-4" />
          Reject
        </Button>
      </div>
    </li>
  );
}
