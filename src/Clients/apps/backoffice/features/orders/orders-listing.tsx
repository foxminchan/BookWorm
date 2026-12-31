"use client";

import { useCallback, useState } from "react";

import { Download } from "lucide-react";

import { API_ENDPOINTS } from "@workspace/api-client/endpoints";
import type { OrderStatus } from "@workspace/types/ordering/orders";
import { Button } from "@workspace/ui/components/button";

import { PageContainer } from "@/components/page-container";
import { StatusFilter } from "@/features/orders/status-filter";
import { OrdersTable } from "@/features/orders/table/table";
import { useCsvExport } from "@/hooks/useCsvExport";

const breadcrumbs = [
  { label: "Admin", href: "/" },
  { label: "Orders", isActive: true },
];

export function OrdersListing() {
  const [statusFilter, setStatusFilter] = useState<OrderStatus | undefined>();
  const { exportCsv, isExporting } = useCsvExport({
    endpoint: API_ENDPOINTS.ordering.orders.export,
    fileName: "orders.csv",
  });

  const handleExport = useCallback(() => {
    const params = new URLSearchParams();
    if (statusFilter) params.set("status", statusFilter);
    void exportCsv(params);
  }, [exportCsv, statusFilter]);

  return (
    <PageContainer
      title="Orders Management"
      description="Manage and track all customer orders"
      breadcrumbs={breadcrumbs}
      action={
        <Button
          variant="outline"
          onClick={handleExport}
          disabled={isExporting}
          className="gap-2"
        >
          <Download className="h-4 w-4" />
          {isExporting ? "Exporting..." : "Export CSV"}
        </Button>
      }
    >
      <StatusFilter
        statusFilter={statusFilter}
        onStatusChange={setStatusFilter}
      />

      <OrdersTable statusFilter={statusFilter} />
    </PageContainer>
  );
}
