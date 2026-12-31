import { Button } from "@workspace/ui/components/button";
import { cn } from "@workspace/ui/lib/utils";

type SimplePaginationProps = Readonly<{
  pageIndex: number;
  totalPages: number;
  totalCount?: number;
  onPageChange: (pageIndex: number) => void;
  className?: string;
}>;

export function SimplePagination({
  pageIndex,
  totalPages,
  totalCount,
  onPageChange,
  className,
}: SimplePaginationProps) {
  if (totalPages <= 1) {
    return null;
  }

  return (
    <div className={cn("flex items-center justify-between text-sm", className)}>
      <span className="text-muted-foreground">
        Page {pageIndex} of {totalPages}
        {totalCount !== undefined ? ` (${totalCount} total)` : null}
      </span>
      <div className="flex gap-2">
        <Button
          variant="outline"
          size="sm"
          onClick={() => onPageChange(Math.max(1, pageIndex - 1))}
          disabled={pageIndex <= 1}
        >
          Previous
        </Button>
        <Button
          variant="outline"
          size="sm"
          onClick={() => onPageChange(Math.min(totalPages, pageIndex + 1))}
          disabled={pageIndex >= totalPages}
        >
          Next
        </Button>
      </div>
    </div>
  );
}
