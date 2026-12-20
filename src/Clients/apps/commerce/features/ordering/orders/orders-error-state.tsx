import { AlertTriangle } from "lucide-react";

import { Button } from "@workspace/ui/components/button";

export default function OrdersErrorState() {
  return (
    <div
      className="border border-border bg-background p-16 text-center"
      role="alert"
    >
      <div className="mx-auto mb-6 flex size-20 items-center justify-center rounded-full bg-secondary">
        <AlertTriangle className="size-10 text-muted-foreground" />
      </div>
      <h2 className="mb-3 font-serif text-2xl font-medium">
        Error Loading Orders
      </h2>
      <p className="mx-auto mb-8 max-w-sm text-muted-foreground">
        We encountered an error while loading your orders. Please try again
        later.
      </p>
      <Button
        type="button"
        onClick={() => globalThis.location.reload()}
        variant="outline"
        aria-label="Retry loading orders"
      >
        Retry
      </Button>
    </div>
  );
}
