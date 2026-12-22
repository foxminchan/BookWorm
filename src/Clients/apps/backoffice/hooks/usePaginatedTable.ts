"use client";

import { useCallback, useEffect, useMemo, useRef } from "react";

import type { SortingState } from "@tanstack/react-table";
import {
  parseAsBoolean,
  parseAsInteger,
  parseAsString,
  useQueryStates,
} from "nuqs";

const DEFAULT_PAGE_SIZE = 10;

type UsePaginatedTableOptions = Readonly<{
  initialPageSize?: number;
  resetKey?: unknown;
}>;

/**
 * Manages table pagination and sorting in shallow URL query state (`nuqs`).
 * Exposes 0-based `pageIndex` for TanStack Table and 1-based `apiPageIndex` for API calls,
 * and resets to page 1 whenever `options.resetKey` changes.
 * @param options - Optional initial page size and reset key that triggers returning to page 1.
 * @returns Pagination/sorting state, API query parameters, change handlers, and spreadable `tableProps`.
 */
export function usePaginatedTable(options?: UsePaginatedTableOptions) {
  const defaultPageSize = options?.initialPageSize ?? DEFAULT_PAGE_SIZE;

  const [state, setState] = useQueryStates(
    {
      page: parseAsInteger.withDefault(1),
      pageSize: parseAsInteger.withDefault(defaultPageSize),
      sortBy: parseAsString,
      sortDesc: parseAsBoolean.withDefault(false),
    },
    { shallow: true },
  );

  const pageIndex = Math.max(0, state.page - 1);
  const { pageSize } = state;

  const sorting = useMemo<SortingState>(
    () => (state.sortBy ? [{ id: state.sortBy, desc: state.sortDesc }] : []),
    [state.sortBy, state.sortDesc],
  );

  const handlePaginationChange = useCallback(
    (newPageIndex: number, newPageSize: number) => {
      void setState({
        page: newPageIndex + 1,
        pageSize: newPageSize,
      });
    },
    [setState],
  );

  const handleSortingChange = useCallback(
    (newSorting: SortingState) => {
      const primary = newSorting[0];
      void setState(
        primary
          ? { sortBy: primary.id, sortDesc: primary.desc }
          : { sortBy: null, sortDesc: null },
      );
    },
    [setState],
  );

  const resetPage = useCallback(() => {
    void setState({ page: 1 });
  }, [setState]);

  const hasResetKey = options !== undefined && "resetKey" in options;
  const prevResetKeyRef = useRef(options?.resetKey);
  useEffect(() => {
    if (!hasResetKey) return;
    if (Object.is(prevResetKeyRef.current, options?.resetKey)) return;
    prevResetKeyRef.current = options?.resetKey;
    resetPage();
  }, [hasResetKey, options?.resetKey, resetPage]);

  const sortingQuery = useMemo(
    () =>
      state.sortBy
        ? {
            orderBy: state.sortBy,
            isDescending: state.sortDesc,
          }
        : {},
    [state.sortBy, state.sortDesc],
  );

  const tableProps = useMemo(
    () => ({
      pageIndex,
      pageSize,
      sorting,
      onPaginationChange: handlePaginationChange,
      onSortingChange: handleSortingChange,
    }),
    [pageIndex, pageSize, sorting, handlePaginationChange, handleSortingChange],
  );

  return {
    pageIndex,
    pageSize,
    sorting,
    sortingQuery,
    /** 1-based page index for API calls */
    apiPageIndex: state.page,
    handlePaginationChange,
    handleSortingChange,
    resetPage,
    tableProps,
  };
}
