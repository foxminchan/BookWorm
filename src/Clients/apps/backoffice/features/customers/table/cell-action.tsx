"use client";

import { useCallback, useState } from "react";

import { Trash2 } from "lucide-react";

import useDeleteBuyer from "@workspace/api-hooks/ordering/buyers/useDeleteBuyer";
import type { Buyer } from "@workspace/types/ordering/buyers";
import { Button } from "@workspace/ui/components/button";
import { toast } from "@workspace/ui/components/sonner";

import { ConfirmDialog } from "@/components/confirm-dialog";

type CellActionProps = Readonly<{
  customer: Buyer;
}>;

export function CellAction({ customer }: CellActionProps) {
  const [openDelete, setOpenDelete] = useState(false);
  const deleteCustomerMutation = useDeleteBuyer();

  const handleDelete = useCallback(() => {
    return new Promise<void>((resolve) => {
      deleteCustomerMutation.mutate(customer.id, {
        onSuccess: () => {
          setOpenDelete(false);
          toast.success("Customer has been deleted");
          resolve();
        },
        onError: (error) => {
          console.error("Failed to delete customer:", error);
          toast.error("Failed to delete customer");
          resolve();
        },
      });
    });
  }, [customer.id, deleteCustomerMutation]);

  return (
    <>
      <div className="flex items-center justify-end gap-2">
        <Button
          variant="ghost"
          size="sm"
          className="text-destructive hover:text-destructive"
          onClick={() => setOpenDelete(true)}
          disabled={deleteCustomerMutation.isPending}
          aria-label={`Delete ${customer.name ?? "customer"}`}
        >
          <Trash2 className="h-4 w-4" />
        </Button>
      </div>

      <ConfirmDialog
        open={openDelete}
        onOpenChange={setOpenDelete}
        title="Delete Customer"
        description={`Are you sure you want to delete "${customer.name ?? "this customer"}"? This action cannot be undone.`}
        actionLabel="Delete"
        actionType="delete"
        isLoading={deleteCustomerMutation.isPending}
        onConfirm={handleDelete}
      />
    </>
  );
}
