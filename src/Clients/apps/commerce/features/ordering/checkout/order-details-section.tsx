import type { OrderStatus } from "@workspace/types/ordering/orders";
import { Badge } from "@workspace/ui/components/badge";
import { formatPrice } from "@workspace/utils/format";
import { getOrderStatusColor } from "@workspace/utils/order";

type OrderDetailsSectionProps = {
  status: OrderStatus;
  total: number;
  buyerName?: string;
  buyerAddress?: string;
};

export default function OrderDetailsSection({
  status,
  total,
  buyerName,
  buyerAddress,
}: Readonly<OrderDetailsSectionProps>) {
  return (
    <div className="mb-24 grid gap-8 border-y border-border py-12 md:grid-cols-3">
      {/* Shipping Address */}
      <div className="space-y-4">
        <h3 className="font-serif text-lg font-medium tracking-wide text-foreground uppercase">
          Shipping Address
        </h3>
        <div className="space-y-1 leading-relaxed text-muted-foreground">
          {buyerName ? (
            <p className="font-medium text-foreground">{buyerName}</p>
          ) : null}
          {buyerAddress ? (
            <p>{buyerAddress}</p>
          ) : (
            <p className="text-muted-foreground italic">No address set</p>
          )}
        </div>
      </div>

      {/* Order Status */}
      <div className="space-y-4">
        <h3 className="font-serif text-lg font-medium tracking-wide text-foreground uppercase">
          Order Status
        </h3>
        <div className="flex flex-col items-start">
          <p className="mb-2 text-sm text-muted-foreground">Current Status</p>
          <Badge
            className={`${getOrderStatusColor(status)} border-0 px-3 py-1 text-base`}
          >
            {status}
          </Badge>
        </div>
      </div>

      {/* Order Total */}
      <div className="space-y-4">
        <h3 className="font-serif text-lg font-medium tracking-wide text-foreground uppercase">
          Order Total
        </h3>
        <div className="flex flex-col items-start">
          <p className="mb-2 text-sm text-muted-foreground">Amount Paid</p>
          <p className="font-serif text-4xl font-medium text-primary">
            {formatPrice(total)}
          </p>
        </div>
      </div>
    </div>
  );
}
