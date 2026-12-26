"use client";

import { Form } from "@formisch/react";
import { AlertCircle, Loader2, RefreshCw } from "lucide-react";

import {
  Alert,
  AlertDescription,
  AlertTitle,
} from "@workspace/ui/components/alert";
import { Button } from "@workspace/ui/components/button";

import { BookFormSkeleton } from "@/components/loading-skeleton";

import { BookInfoCard } from "./book-info-card";
import { ClassificationCard } from "./classification-card";
import { ImageCard } from "./image-card";
import { useBookForm } from "./use-book-form";

type BookFormProps = Readonly<{
  bookId?: string;
}>;

export function BookForm({ bookId }: BookFormProps) {
  const {
    form,
    bookData,
    authors,
    categories,
    publishers,
    imagePreview,
    hasVersionConflict,
    isLoadingBook,
    isLoadingClassificationData,
    isSubmitting,
    isSubmitDisabled,
    onSubmit,
    handleReloadLatest,
    handleImageSelect,
    handleImageRemove,
    handleImageError,
    handleCancel,
  } = useBookForm(bookId);

  if (bookId && isLoadingBook) {
    return <BookFormSkeleton />;
  }

  const submitLabel = bookId ? "Update Book" : "Create Book";
  const submittingLabel = bookId ? "Updating..." : "Creating...";

  return (
    <Form of={form} onSubmit={onSubmit} className="space-y-6">
      {hasVersionConflict && (
        <Alert variant="destructive">
          <AlertCircle className="h-4 w-4" />
          <AlertTitle>Version conflict detected</AlertTitle>
          <AlertDescription className="flex flex-wrap items-center justify-between gap-3">
            <span>
              This book was updated elsewhere since you opened it. Reload the
              latest version before saving your changes.
            </span>
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={handleReloadLatest}
            >
              <RefreshCw className="mr-1.5 h-3.5 w-3.5" />
              Reload latest version
            </Button>
          </AlertDescription>
        </Alert>
      )}

      <BookInfoCard form={form} isEdit={!!bookId} />

      <ClassificationCard
        form={form}
        categories={categories}
        publishers={publishers}
        authors={authors}
        isLoading={isLoadingClassificationData}
      />

      <ImageCard
        bookId={bookId}
        bookName={bookData?.name ?? undefined}
        imagePreview={imagePreview}
        onImageSelect={handleImageSelect}
        onImageRemove={handleImageRemove}
        onImageError={handleImageError}
      />

      <div className="flex gap-4">
        <Button type="button" variant="outline" onClick={handleCancel}>
          Cancel
        </Button>
        <Button type="submit" disabled={isSubmitDisabled}>
          {isSubmitting ? (
            <>
              <Loader2 className="mr-2 h-4 w-4 animate-spin" />
              {submittingLabel}
            </>
          ) : (
            submitLabel
          )}
        </Button>
      </div>
    </Form>
  );
}
