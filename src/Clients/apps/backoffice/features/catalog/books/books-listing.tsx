"use client";

import { useCallback, useEffect, useRef, useState } from "react";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";

import { Plus } from "lucide-react";

import type { ListBooksQuery } from "@workspace/types/catalog/books";
import { Button } from "@workspace/ui/components/button";

import { PageContainer } from "@/components/page-container";
import { BooksFilters } from "@/features/catalog/books/books-filters";
import { BooksTable } from "@/features/catalog/books/table/table";

const breadcrumbs = [
  { label: "Admin", href: "/" },
  { label: "Books", isActive: true },
];

export function BooksListing() {
  const searchParams = useSearchParams();
  const router = useRouter();
  const newBookId = searchParams.get("new");
  const hasCleanedUrl = useRef(false);

  const [query, setQuery] = useState<
    Omit<ListBooksQuery, "pageIndex" | "pageSize">
  >({});
  const [highlightedBookId, setHighlightedBookId] = useState<string | null>(
    newBookId,
  );

  useEffect(() => {
    if (newBookId && !hasCleanedUrl.current) {
      hasCleanedUrl.current = true;
      const params = new URLSearchParams(searchParams.toString());
      params.delete("new");
      const nextUrl =
        params.size > 0 ? `/books?${params.toString()}` : "/books";
      router.replace(nextUrl, { scroll: false });
    }
  }, [newBookId, router, searchParams]);

  useEffect(() => {
    if (!highlightedBookId) return;
    const timeout = setTimeout(() => setHighlightedBookId(null), 3000);
    return () => clearTimeout(timeout);
  }, [highlightedBookId]);

  const handleFiltersChange = useCallback(
    (newQuery: Omit<ListBooksQuery, "pageIndex" | "pageSize">) => {
      setQuery(newQuery);
    },
    [],
  );

  return (
    <PageContainer
      title="Books Management"
      description="Manage your book inventory"
      breadcrumbs={breadcrumbs}
      action={
        <Button
          render={
            <Link href="/books/new">
              <Plus className="h-4 w-4" />
              Add New Book
            </Link>
          }
          nativeButton={false}
          className="gap-2"
        />
      }
    >
      <BooksFilters onFiltersChange={handleFiltersChange} />
      <BooksTable query={query} highlightedBookId={highlightedBookId} />
    </PageContainer>
  );
}
