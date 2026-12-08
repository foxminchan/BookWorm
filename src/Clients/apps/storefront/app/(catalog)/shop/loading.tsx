import { Skeleton } from "@workspace/ui/components/skeleton";

import { BookCardSkeleton } from "@/components/loading-skeleton";
import { SHOP_ITEMS_PER_PAGE } from "@/config/app-config";

const SKELETON_KEYS = Array.from(
  { length: SHOP_ITEMS_PER_PAGE },
  (_, idx) => `shop-loading-${idx}`,
);

export default function ShopLoading() {
  return (
    <div className="container mx-auto grow px-4 py-8">
      <div className="flex flex-col gap-8 md:flex-row">
        <aside
          className="hidden w-64 shrink-0 space-y-6 md:block"
          aria-hidden="true"
        >
          <div className="space-y-3">
            <Skeleton className="h-5 w-28" />
            <Skeleton className="h-4 w-full" />
          </div>
          {Array.from({ length: 3 }, (_, idx) => (
            <div key={`filter-skeleton-${idx}`} className="space-y-2.5">
              <Skeleton className="h-5 w-24" />
              <Skeleton className="h-4 w-40" />
              <Skeleton className="h-4 w-36" />
              <Skeleton className="h-4 w-32" />
            </div>
          ))}
        </aside>

        <section className="grow">
          <div className="mb-8 flex flex-col items-start justify-between gap-4 sm:flex-row sm:items-center">
            <div className="space-y-2">
              <Skeleton className="h-9 w-48" />
              <Skeleton className="h-4 w-36" />
            </div>
            <Skeleton className="h-9 w-45 rounded-full" />
          </div>

          <output
            className="mb-12 grid grid-cols-2 gap-6 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4"
            aria-label="Loading books"
          >
            {SKELETON_KEYS.map((key) => (
              <BookCardSkeleton key={key} />
            ))}
          </output>
        </section>
      </div>
    </div>
  );
}
