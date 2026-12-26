"use client";

import { useRouter } from "next/navigation";

import useSimilarBooks from "@workspace/api-hooks/catalog/books/useSimilarBooks";
import { Skeleton } from "@workspace/ui/components/skeleton";

import { BookCard } from "@/components/book-card";

type SimilarBooksSectionProps = {
  bookId: string;
  limit?: number;
};

export function SimilarBooksSection({
  bookId,
  limit = 4,
}: Readonly<SimilarBooksSectionProps>) {
  const router = useRouter();
  const { data: books, isLoading, isError } = useSimilarBooks(bookId, limit);

  if (isError || (!isLoading && (!books || books.length === 0))) {
    return null;
  }

  return (
    <section
      id="similar-books"
      className="mx-auto max-w-6xl"
      aria-labelledby="similar-books-heading"
    >
      <h2
        id="similar-books-heading"
        className="mb-8 font-serif text-2xl font-medium md:text-3xl"
      >
        You may also like
      </h2>

      {isLoading ? (
        <div
          className="grid grid-cols-2 gap-6 md:grid-cols-4"
          aria-busy="true"
          aria-label="Loading similar books"
        >
          {Array.from(
            { length: limit },
            (_, index) => `similar-book-skeleton-${index}`,
          ).map((skeletonKey) => (
            <div key={skeletonKey} className="space-y-3">
              <Skeleton className="aspect-3/4 w-full rounded-lg" />
              <Skeleton className="h-4 w-2/3" />
              <Skeleton className="h-4 w-1/2" />
            </div>
          ))}
        </div>
      ) : (
        <div className="grid grid-cols-2 gap-6 md:grid-cols-4">
          {books?.map((similarBook) => (
            <BookCard
              key={similarBook.id}
              book={similarBook}
              onClick={() => router.push(`/shop/${similarBook.id}`)}
            />
          ))}
        </div>
      )}
    </section>
  );
}
