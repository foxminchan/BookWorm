"use client";

import useBooks from "@workspace/api-hooks/catalog/books/useBooks";
import type { Book, ListBooksQuery } from "@workspace/types/catalog/books";

import { FilterTable } from "@/components/filter-table";
import { usePaginatedTable } from "@/hooks/usePaginatedTable";

import { columns } from "./columns";

const getBookRowId = (row: Book) => row.id;
const EMPTY_BOOKS: Book[] = [];

type BooksTableProps = Readonly<{
  query: Omit<ListBooksQuery, "pageIndex" | "pageSize">;
  highlightedBookId?: string | null;
}>;

export function BooksTable({ query, highlightedBookId }: BooksTableProps) {
  const queryKey = JSON.stringify(query);
  const { pageSize, sortingQuery, apiPageIndex, tableProps } =
    usePaginatedTable({ resetKey: queryKey });

  const fullQuery: ListBooksQuery = {
    ...query,
    pageIndex: apiPageIndex,
    pageSize,
    ...sortingQuery,
  };

  const { data, isLoading } = useBooks(fullQuery);

  const books = data?.items ?? EMPTY_BOOKS;
  const totalCount = data?.totalCount ?? 0;

  return (
    <FilterTable
      columns={columns}
      data={books}
      title="All Books"
      description={`Total: ${totalCount} books`}
      totalCount={totalCount}
      isLoading={isLoading}
      highlightedId={highlightedBookId}
      getRowId={getBookRowId}
      {...tableProps}
    />
  );
}
