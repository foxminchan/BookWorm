"use client";

import { useState } from "react";

import { PageContainer } from "@/components/page-container";
import { BookSelector } from "@/features/reviews/book-selector";
import { ModerationQueue } from "@/features/reviews/moderation/moderation-queue";
import { ReviewsTable } from "@/features/reviews/table/table";

const breadcrumbs = [
  { label: "Admin", href: "/" },
  { label: "Reviews", isActive: true },
];

export function ReviewsListing() {
  const [selectedBookId, setSelectedBookId] = useState("");

  return (
    <PageContainer
      title="Reviews Management"
      description="Moderate customer reviews for your books"
      breadcrumbs={breadcrumbs}
    >
      <ModerationQueue />

      <div className="rounded-lg border border-border bg-card p-6">
        <BookSelector
          onBookSelect={setSelectedBookId}
          selectedBookId={selectedBookId}
        />
      </div>

      {selectedBookId ? (
        <ReviewsTable bookId={selectedBookId} />
      ) : (
        <div className="flex items-center justify-center rounded-lg border border-dashed border-border bg-muted/50 p-12 text-center">
          <p className="text-muted-foreground">
            Select a book above to view and manage its reviews
          </p>
        </div>
      )}
    </PageContainer>
  );
}
