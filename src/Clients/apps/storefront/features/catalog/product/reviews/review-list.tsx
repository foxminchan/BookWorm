"use client";

import { BadgeCheck, Star, User } from "lucide-react";

import { Pagination } from "@workspace/storefront-shell/components/pagination";
import type { Feedback } from "@workspace/types/rating";
import { Badge } from "@workspace/ui/components/badge";
import { Separator } from "@workspace/ui/components/separator";
import { cn } from "@workspace/ui/lib/utils";

type ReviewListProps = {
  reviews: Feedback[];
  currentPage: number;
  totalPages: number;
  onPageChange: (page: number) => void;
};

export default function ReviewList({
  reviews,
  currentPage,
  totalPages,
  onPageChange,
}: Readonly<ReviewListProps>) {
  return (
    <div className="space-y-8 lg:col-span-2">
      {reviews.map((feedback) => (
        <div key={feedback.id} className="group">
          <div className="mb-4 flex items-center justify-between">
            <div className="flex items-center gap-3">
              <div className="flex size-10 items-center justify-center rounded-full bg-secondary">
                <User className="size-5 text-muted-foreground" />
              </div>
              <div>
                <div className="flex flex-wrap items-center gap-2">
                  <p className="font-medium">
                    {feedback.firstName ?? ""} {feedback.lastName ?? ""}
                  </p>
                  {feedback.isVerifiedPurchase && (
                    <Badge variant="secondary" className="gap-1 text-xs">
                      <BadgeCheck className="size-3" aria-hidden="true" />
                      Verified purchase
                    </Badge>
                  )}
                </div>
                <div className="flex gap-0.5">
                  {[1, 2, 3, 4, 5].map((star) => (
                    <Star
                      key={star}
                      className={cn(
                        "size-3",
                        star <= feedback.rating
                          ? "fill-primary text-primary"
                          : "text-muted-foreground/30",
                      )}
                    />
                  ))}
                </div>
              </div>
            </div>
          </div>
          <p className="pl-13 leading-relaxed text-muted-foreground">
            {feedback.comment}
          </p>
          <Separator className="mt-8 group-last:hidden" aria-hidden="true" />
        </div>
      ))}

      {totalPages > 1 && (
        <div className="pt-8">
          <Pagination
            currentPage={currentPage}
            totalPages={totalPages}
            onPageChange={onPageChange}
          />
        </div>
      )}
    </div>
  );
}
