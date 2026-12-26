import { Skeleton } from "@workspace/ui/components/skeleton";

export default function WishlistLoading() {
  return (
    <div className="container mx-auto max-w-4xl px-4 py-10">
      <Skeleton className="mb-6 h-9 w-40" />
      <div className="space-y-4" aria-busy="true" aria-label="Loading wishlist">
        <Skeleton className="h-24 w-full" />
        <Skeleton className="h-24 w-full" />
        <Skeleton className="h-24 w-full" />
      </div>
    </div>
  );
}
