"use client";

import { ChevronLeft, ChevronRight } from "lucide-react";

import { Button } from "@workspace/ui/components/button";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@workspace/ui/components/select";

import { PAGE_SIZES } from "@/config/app-config";

type FilterTablePaginationProps = Readonly<{
  pageIndex: number;
  pageSize: number;
  totalPages: number;
  rowCount: number;
  totalCount: number;
  onPreviousPage: () => void;
  onNextPage: () => void;
  onPageSizeChange: (newSize: number) => void;
}>;

export function FilterTablePagination({
  pageIndex,
  pageSize,
  totalPages,
  rowCount,
  totalCount,
  onPreviousPage,
  onNextPage,
  onPageSizeChange,
}: FilterTablePaginationProps) {
  return (
    <nav
      className="flex items-center justify-between px-2 py-4"
      aria-label="Table pagination"
    >
      <div className="flex-1 text-sm text-muted-foreground">
        {rowCount} of {totalCount} row(s) total.
      </div>
      <div className="flex items-center space-x-6 lg:space-x-8">
        <div className="flex items-center space-x-2">
          <p className="text-sm font-medium" id="rows-per-page-label">
            Rows per page
          </p>
          <Select
            value={pageSize.toString()}
            onValueChange={(value) =>
              onPageSizeChange(Number.parseInt(String(value), 10))
            }
          >
            <SelectTrigger
              className="h-8 w-17.5"
              aria-labelledby="rows-per-page-label"
            >
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectGroup>
                {PAGE_SIZES.map((size) => (
                  <SelectItem key={size} value={size.toString()}>
                    {size}
                  </SelectItem>
                ))}
              </SelectGroup>
            </SelectContent>
          </Select>
        </div>
        <div
          className="flex w-25 items-center justify-center text-sm font-medium"
          aria-live="polite"
        >
          Page {pageIndex + 1} of {Math.max(1, totalPages)}
        </div>
        <div className="flex items-center space-x-2">
          <Button
            variant="outline"
            size="sm"
            onClick={onPreviousPage}
            disabled={pageIndex === 0}
            aria-label="Go to previous page"
          >
            <ChevronLeft className="mr-2 h-4 w-4" />
            Previous
          </Button>
          <Button
            variant="outline"
            size="sm"
            onClick={onNextPage}
            disabled={pageIndex >= totalPages - 1}
            aria-label="Go to next page"
          >
            Next
            <ChevronRight className="ml-2 h-4 w-4" />
          </Button>
        </div>
      </div>
    </nav>
  );
}
