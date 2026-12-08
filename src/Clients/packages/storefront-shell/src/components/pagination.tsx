"use client";

import { useMemo } from "react";

import Link from "next/link";

import {
  ChevronLeft,
  ChevronRight,
  ChevronsLeft,
  ChevronsRight,
} from "lucide-react";

import { Button } from "@workspace/ui/components/button";

const VISIBLE_PAGES = 5;

type PaginationProps = {
  currentPage: number;
  totalPages: number;
  onPageChange: (page: number) => void;
  getPageHref?: (page: number) => string;
};

export function Pagination({
  currentPage,
  totalPages,
  onPageChange,
  getPageHref,
}: Readonly<PaginationProps>) {
  const pageNumbers = useMemo(() => {
    const count = Math.min(VISIBLE_PAGES, totalPages);
    const half = Math.floor(VISIBLE_PAGES / 2);
    const start = Math.min(
      Math.max(1, currentPage - half),
      Math.max(1, totalPages - VISIBLE_PAGES + 1),
    );

    return Array.from({ length: count }, (_, i) => start + i);
  }, [currentPage, totalPages]);

  if (totalPages <= 1) return null;

  const renderControl = ({
    key,
    targetPage,
    disabled,
    variant = "outline",
    size = "icon",
    className = "rounded-full",
    ariaLabel,
    ariaCurrent,
    children,
  }: {
    key?: string | number;
    targetPage: number;
    disabled?: boolean;
    variant?: "default" | "outline";
    size?: "default" | "icon";
    className?: string;
    ariaLabel: string;
    ariaCurrent?: "page";
    children: React.ReactNode;
  }) => {
    if (getPageHref && !disabled) {
      return (
        <Button
          key={key}
          variant={variant}
          size={size}
          className={className}
          aria-label={ariaLabel}
          aria-current={ariaCurrent}
          nativeButton={false}
          render={
            <Link
              href={getPageHref(targetPage)}
              onClick={(e) => {
                if (
                  e.metaKey ||
                  e.ctrlKey ||
                  e.shiftKey ||
                  e.altKey ||
                  e.button !== 0
                ) {
                  return;
                }
                e.preventDefault();
                onPageChange(targetPage);
              }}
            />
          }
        >
          {children}
        </Button>
      );
    }

    return (
      <Button
        key={key}
        variant={variant}
        size={size}
        onClick={() => onPageChange(targetPage)}
        disabled={disabled}
        className={className}
        aria-label={ariaLabel}
        aria-current={ariaCurrent}
      >
        {children}
      </Button>
    );
  };

  return (
    <nav
      className="flex items-center justify-center gap-3"
      aria-label="Pagination navigation"
    >
      {renderControl({
        targetPage: 1,
        disabled: currentPage === 1,
        ariaLabel: "Go to first page",
        children: <ChevronsLeft className="size-4" aria-hidden="true" />,
      })}

      {renderControl({
        targetPage: currentPage - 1,
        disabled: currentPage === 1,
        ariaLabel: "Go to previous page",
        children: <ChevronLeft className="size-4" aria-hidden="true" />,
      })}

      <div className="flex items-center gap-2">
        {pageNumbers.map((page) =>
          renderControl({
            key: page,
            targetPage: page,
            variant: currentPage === page ? "default" : "outline",
            size: "default",
            className: "size-11 rounded-full p-0",
            ariaLabel: `${currentPage === page ? "Current page," : "Go to"} page ${page} of ${totalPages}`,
            ariaCurrent: currentPage === page ? "page" : undefined,
            children: page,
          }),
        )}
      </div>

      {renderControl({
        targetPage: currentPage + 1,
        disabled: currentPage === totalPages,
        ariaLabel: "Go to next page",
        children: <ChevronRight className="size-4" aria-hidden="true" />,
      })}

      {renderControl({
        targetPage: totalPages,
        disabled: currentPage === totalPages,
        ariaLabel: `Go to last page, page ${totalPages}`,
        children: <ChevronsRight className="size-4" aria-hidden="true" />,
      })}
    </nav>
  );
}
