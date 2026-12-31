"use client";

import { type ReactNode, useCallback, useState } from "react";

import { ShieldAlert } from "lucide-react";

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

import { SimplePagination } from "@/components/simple-pagination";
import { ModerationQueueItem } from "@/features/reviews/moderation/moderation-queue-item";

const EMPTY_QUEUE: Feedback[] = [];
const PAGE_SIZE = 20;
const QUEUE_STATUSES: readonly Extract<
  ModerationStatus,
  "Flagged" | "Pending"
>[] = ["Flagged", "Pending"];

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

  let queueContent: ReactNode;
  if (isLoading) {
    queueContent = (
      <p className="text-sm text-muted-foreground">
        Loading moderation queue...
      </p>
    );
  } else if (items.length === 0) {
    queueContent = (
      <p className="text-sm text-muted-foreground">
        No {status.toLowerCase()} reviews awaiting moderation.
      </p>
    );
  } else {
    queueContent = (
      <>
        <ul className="divide-y divide-border">
          {items.map((feedback) => (
            <ModerationQueueItem
              key={feedback.id}
              feedback={feedback}
              fallbackStatus={status}
              isBusy={activeId === feedback.id}
              onApprove={handleApprove}
              onReject={handleReject}
            />
          ))}
        </ul>
        <SimplePagination
          pageIndex={pageIndex}
          totalPages={totalPages}
          onPageChange={setPageIndex}
          className="mt-4 border-t border-border pt-4 text-xs"
        />
      </>
    );
  }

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
      <CardContent>{queueContent}</CardContent>
    </Card>
  );
}
