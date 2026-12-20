import { Package } from "lucide-react";

import { formatPrice } from "@workspace/utils/format";

type OrderItem = {
  id: string;
  name?: string | null;
  quantity: number;
  price: number;
};

type OrderItemsListProps = {
  items: OrderItem[];
};

export default function OrderItemsList({
  items,
}: Readonly<OrderItemsListProps>) {
  return (
    <div className="overflow-hidden rounded-lg border border-border/40 bg-background">
      <div className="border-b border-border/40 px-6 py-4">
        <div className="flex items-center gap-2">
          <Package className="size-5 text-muted-foreground" />
          <h2 className="font-serif text-xl font-semibold">Order Items</h2>
        </div>
      </div>
      <div className="divide-y divide-border/40">
        {items.map((item) => (
          <div
            key={item.id}
            className="px-6 py-4 transition-colors hover:bg-secondary/20"
          >
            <div className="flex items-center justify-between">
              <div className="flex-1">
                <h3 className="mb-1 font-medium">
                  {item.name ?? "Unnamed Item"}
                </h3>
                <p className="text-sm text-muted-foreground">
                  Quantity: {item.quantity}
                </p>
              </div>
              <div className="text-right">
                <p className="font-semibold">
                  {formatPrice(item.price * item.quantity)}
                </p>
                <p className="text-xs text-muted-foreground">
                  {formatPrice(item.price)} each
                </p>
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
