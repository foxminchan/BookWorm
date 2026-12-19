"use client";

import useOrders from "@workspace/api-hooks/ordering/orders/useOrders";
import type {
  ListOrdersQuery,
  Order,
  OrderStatus,
} from "@workspace/types/ordering/orders";

import { FilterTable } from "@/components/filter-table";
import { usePaginatedTable } from "@/hooks/usePaginatedTable";

import { columns } from "./columns";

const EMPTY_ORDERS: Order[] = [];

type OrdersTableProps = Readonly<{
  statusFilter?: OrderStatus;
}>;

export function OrdersTable({ statusFilter }: OrdersTableProps) {
  const { pageSize, sortingQuery, apiPageIndex, tableProps } =
    usePaginatedTable({ resetKey: statusFilter });

  const query: ListOrdersQuery = {
    pageIndex: apiPageIndex,
    pageSize,
    ...(statusFilter && { status: statusFilter }),
    ...sortingQuery,
  };

  const { data, isLoading } = useOrders(query);

  const orders = data?.items ?? EMPTY_ORDERS;
  const totalCount = data?.totalCount ?? 0;

  return (
    <FilterTable
      columns={columns}
      data={orders}
      title="All Orders"
      description={`Total: ${totalCount} orders`}
      totalCount={totalCount}
      isLoading={isLoading}
      {...tableProps}
    />
  );
}
