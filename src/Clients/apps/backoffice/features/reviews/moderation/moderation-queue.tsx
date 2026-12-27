"use client";

import { useCallback, useState } from "react";

import { Check, ShieldAlert, Star, X } from "lucide-react";

import useApproveFeedback from "@workspace/api-hooks/rating/useApproveFeedback";
import useModerationQueue from "@workspace/api-hooks/rating/useModerationQueue";
import useRejectFeedback from "@workspace/api-hooks/rating/useRejectFeedback";
import type { Feedback, ModerationStatus } from "@workspace/types/rating";
import { Badge } from "@workspace/ui/components/badge";
import { Button } from "@workspace/ui/components/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@workspace/ui/components/card";
import { toast } from "@workspace/ui/components/sonner";

const EMPTY_QUEUE: Feedback[] = [];
const PAGE_SIZE = 20;
const QUEUE_STATUSES: readonly Extract<
  ModerationStatus,
  "Flagged" | "Pending"
>[] = ["Flagged", "Pending"];

function getCustomerName(feedback: Feedback): string {
  const fullName = [feedback.firstName, feedback.lastName]
    .filter(Boolean)
    .join(" ");
  return fullName || "Anonymous";
}

export function ModerationQueue() {
  const [status, setStatus] =
    useState<Extract<ModerationStatus, "Flagged" | "Pending">>("Flagged");
  const [pageIndex, setPageIndex] = useState(1);
  const [activeId, setActiveId] = useState<string | null>(null);

  const { data, isLoading } = useModerationQueue({
    status,
    pageIndex,
    pageSize: PAGE_SIZE,
  });

  const { mutateAsync: approveFeedback } = useApproveFeedback();
  const { mutateAsync: rejectFeedback } = useRejectFeedback();

  const handleStatusChange = useCallback(
    (nextStatus: Extract<ModerationStatus, "Flagged" | "Pending">) => {
      setStatus(nextStatus);
      setPageIndex(1);
    },
    [],
  );

  const handleApprove = useCallback(
    async (feedback: Feedback) => {
      setActiveId(feedback.id);
      try {
        await approveFeedback(
          { id: feedback.id, bookId: feedback.bookId },
          {
            onSuccess: () => {
              toast.success("Review approved and published");
            },
            onError: () => {
              toast.error("Failed to approve review");
            },
          },
        );
      } catch (error) {
        console.error("Failed to approve review", {
          feedbackId: feedback.id,
          bookId: feedback.bookId,
          error,
        });
      } finally {
        setActiveId(null);
      }
    },
    [approveFeedback],
  );

  const handleReject = useCallback(
    async (feedback: Feedback) => {
      setActiveId(feedback.id);
      try {
        await rejectFeedback(
          {
            id: feedback.id,
            bookId: feedback.bookId,
            reason: feedback.moderationReason ?? undefined,
          },
          {
            onSuccess: () => {
              toast.success("Review rejected");
            },
            onError: () => {
              toast.error("Failed to reject review");
            },
          },
        );
      } catch (error) {
        console.error("Failed to reject review", {
          feedbackId: feedback.id,
          bookId: feedback.bookId,
          error,
        });
      } finally {
        setActiveId(null);
      }
    },
    [rejectFeedback],
  );

  const items = data?.items ?? EMPTY_QUEUE;
  const totalCount = data?.totalCount ?? 0;
  const totalPages = Math.max(1, Math.ceil(totalCount / PAGE_SIZE));

  return (
    <Card>
      <CardHeader className="flex flex-col gap-3 space-y-0 pb-4 sm:flex-row sm:items-center sm:justify-between">
        <div className="space-y-1">
          <CardTitle className="flex items-center gap-2 text-lg">
            <ShieldAlert className="h-5 w-5 text-amber-500" />
            AI Moderation Queue
          </CardTitle>
          <CardDescription>
            Reviews flagged by automated AI moderation awaiting staff review
          </CardDescription>
        </div>
        <div className="flex items-center gap-2">
          <div className="flex items-center gap-1">
            {QUEUE_STATUSES.map((queueStatus) => (
              <Button
                key={queueStatus}
                variant={status === queueStatus ? "default" : "outline"}
                size="sm"
                onClick={() => handleStatusChange(queueStatus)}
              >
                {queueStatus}
              </Button>
            ))}
          </div>
          <Badge variant={totalCount > 0 ? "destructive" : "secondary"}>
            {totalCount} {status.toLowerCase()}
          </Badge>
        </div>
      </CardHeader>
      <CardContent>
        {isLoading ? (
          <p className="text-sm text-muted-foreground">
            Loading moderation queue...
          </p>
        ) : items.length === 0 ? (
          <p className="text-sm text-muted-foreground">
            No {status.toLowerCase()} reviews awaiting moderation.
          </p>
        ) : (
          <>
            <ul className="divide-y divide-border">
              {items.map((feedback) => {
                const isItemBusy = activeId === feedback.id;
                const customerName = getCustomerName(feedback);
                return (
                  <li
                    key={feedback.id}
                    className="flex flex-col gap-3 py-4 sm:flex-row sm:items-start sm:justify-between"
                  >
                    <div className="space-y-1.5">
                      <div className="flex flex-wrap items-center gap-2">
                        <span className="font-medium">{customerName}</span>
                        <span className="flex items-center gap-1 text-sm text-muted-foreground">
                          <Star className="h-3.5 w-3.5 fill-yellow-400 text-yellow-400" />
                          {feedback.rating.toFixed(1)}
                        </span>
                        <Badge variant="outline" className="text-xs">
                          {feedback.moderationStatus ?? status}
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
                        disabled={isItemBusy}
                        onClick={() => handleApprove(feedback)}
                        aria-label={`Approve review from ${customerName}`}
                      >
                        <Check className="mr-1 h-4 w-4" />
                        Approve
                      </Button>
                      <Button
                        variant="destructive"
                        size="sm"
                        disabled={isItemBusy}
                        onClick={() => handleReject(feedback)}
                        aria-label={`Reject review from ${customerName}`}
                      >
                        <X className="mr-1 h-4 w-4" />
                        Reject
                      </Button>
                    </div>
                  </li>
                );
              })}
            </ul>
            {totalPages > 1 ? (
              <div className="mt-4 flex items-center justify-between border-t border-border pt-4">
                <p className="text-xs text-muted-foreground">
                  Page {pageIndex} of {totalPages}
                </p>
                <div className="flex items-center gap-2">
                  <Button
                    variant="outline"
                    size="sm"
                    disabled={pageIndex <= 1}
                    onClick={() => setPageIndex((p) => Math.max(1, p - 1))}
                  >
                    Previous
                  </Button>
                  <Button
                    variant="outline"
                    size="sm"
                    disabled={pageIndex >= totalPages}
                    onClick={() =>
                      setPageIndex((p) => Math.min(totalPages, p + 1))
                    }
                  >
                    Next
                  </Button>
                </div>
              </div>
            ) : null}
          </>
        )}
      </CardContent>
    </Card>
  );
}
