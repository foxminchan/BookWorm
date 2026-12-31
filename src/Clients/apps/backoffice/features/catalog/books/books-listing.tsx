"use client";

import { useCallback, useEffect, useRef, useState } from "react";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";

import { Download, Plus } from "lucide-react";

import { API_ENDPOINTS } from "@workspace/api-client/endpoints";
import type { ListBooksQuery } from "@workspace/types/catalog/books";
import { Button } from "@workspace/ui/components/button";

import { PageContainer } from "@/components/page-container";
import { BooksFilters } from "@/features/catalog/books/books-filters";
import { BooksTable } from "@/features/catalog/books/table/table";
import { useCsvExport } from "@/hooks/useCsvExport";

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

  const { exportCsv, isExporting } = useCsvExport({
    endpoint: API_ENDPOINTS.catalog.books.export,
    fileName: "catalog.csv",
  });

  const handleExport = useCallback(() => {
    const params = new URLSearchParams();
    if (query.orderBy) params.set("orderBy", query.orderBy);
    if (query.isDescending !== undefined) {
      params.set("isDescending", String(query.isDescending));
    }
    if (query.search) params.set("search", query.search);
    if (query.minPrice !== undefined) {
      params.set("minPrice", String(query.minPrice));
    }
    if (query.maxPrice !== undefined) {
      params.set("maxPrice", String(query.maxPrice));
    }
    for (const id of query.categoryId ?? []) {
      params.append("categoryId", id);
    }
    for (const id of query.publisherId ?? []) {
      params.append("publisherId", id);
    }
    for (const id of query.authorIds ?? []) {
      params.append("authorIds", id);
    }
    void exportCsv(params);
  }, [exportCsv, query]);

  return (
    <PageContainer
      title="Books Management"
      description="Manage your book inventory"
      breadcrumbs={breadcrumbs}
      action={
        <div className="flex items-center gap-2">
          <Button
            variant="outline"
            onClick={handleExport}
            disabled={isExporting}
            className="gap-2"
          >
            <Download className="h-4 w-4" />
            {isExporting ? "Exporting..." : "Export CSV"}
          </Button>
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
        </div>
      }
    >
      <BooksFilters onFiltersChange={handleFiltersChange} />
      <BooksTable query={query} highlightedBookId={highlightedBookId} />
    </PageContainer>
  );
}
