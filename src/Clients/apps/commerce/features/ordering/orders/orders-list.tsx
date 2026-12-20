import Link from "next/link";

import { ChevronRight } from "lucide-react";

import type { Order } from "@workspace/types/ordering/orders";
import { Badge } from "@workspace/ui/components/badge";
import { formatDate, formatPrice } from "@workspace/utils/format";
import { getOrderStatusColorBordered } from "@workspace/utils/order";

type OrdersListProps = {
  orders: Order[];
};

function OrderCard({ order }: Readonly<{ order: Order }>) {
  return (
    <Link
      href={`/account/orders/${order.id}`}
      aria-label={`View order ${order.id}`}
    >
      <div className="group cursor-pointer border-b border-border/40 bg-background p-8 transition-all duration-300 last:border-b-0 hover:bg-secondary/20">
        <div className="flex items-start justify-between gap-6">
          <div className="min-w-0 flex-1">
            <div className="mb-6 flex items-center gap-4">
              <div>
                <p className="mb-1 text-xs tracking-widest text-muted-foreground uppercase">
                  Order ID
                </p>
                <h3 className="font-serif text-2xl font-medium">{order.id}</h3>
              </div>
              <Badge
                className={`${getOrderStatusColorBordered(order.status)} px-3 py-1 text-xs font-semibold`}
              >
                {order.status}
              </Badge>
            </div>

            <div className="grid grid-cols-2 gap-6 border-t border-border pt-6 md:grid-cols-3">
              <div>
                <p className="mb-2 text-xs tracking-widest text-muted-foreground uppercase">
                  Order Date
                </p>
                <p className="font-medium">{formatDate(order.date)}</p>
              </div>
              <div>
                <p className="mb-2 text-xs tracking-widest text-muted-foreground uppercase">
                  Total Amount
                </p>
                <p className="font-serif text-lg font-medium">
                  {formatPrice(order.total)}
                </p>
              </div>
              <div className="col-span-2 flex items-end md:col-span-1">
                <span
                  className="-ml-2 inline-flex items-center gap-2 text-sm font-medium text-primary transition-transform group-hover:translate-x-1 group-hover:text-primary/80"
                  aria-hidden="true"
                >
                  View Details
                  <ChevronRight className="size-4" />
                </span>
              </div>
            </div>
          </div>
        </div>
      </div>
    </Link>
  );
}

export default function OrdersList({ orders }: Readonly<OrdersListProps>) {
  return (
    <div className="space-y-px border border-border/40 bg-border/40">
      {orders.map((order) => (
        <OrderCard key={order.id} order={order} />
      ))}
    </div>
  );
}
