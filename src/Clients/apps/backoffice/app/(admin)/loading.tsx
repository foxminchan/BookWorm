import {
  KPICardsSkeleton,
  RecentOrdersTableSkeleton,
} from "@/components/loading-skeleton";

export default function AdminLoading() {
  return (
    <div className="space-y-6">
      <KPICardsSkeleton />
      <RecentOrdersTableSkeleton />
    </div>
  );
}
