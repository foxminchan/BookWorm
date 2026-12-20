import { Check, Trash2 } from "lucide-react";

import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from "@workspace/ui/components/alert-dialog";
import { Button } from "@workspace/ui/components/button";

type BasketHeaderProps = {
  hasChanges: boolean;
  hasItems: boolean;
  onSaveChanges: () => void;
  onClearBasket: () => void;
};

export default function BasketHeader({
  hasChanges,
  hasItems,
  onSaveChanges,
  onClearBasket,
}: Readonly<BasketHeaderProps>) {
  return (
    <div className="mx-auto mb-12 max-w-5xl">
      <div className="flex items-center justify-between gap-4">
        <h1 className="font-serif text-4xl font-medium">Your Basket</h1>
        <div className="flex items-center gap-3 md:gap-4">
          {hasChanges && (
            <Button
              variant="outline"
              className="animate-in gap-2 rounded-full border-primary bg-transparent text-sm text-primary duration-300 fade-in slide-in-from-right-4 hover:bg-primary/5 md:text-base"
              onClick={onSaveChanges}
            >
              <Check className="size-4" />{" "}
              <span className="hidden sm:inline">Save Changes</span>
              <span className="sm:hidden">Save</span>
            </Button>
          )}
          {hasItems && (
            <AlertDialog>
              <AlertDialogTrigger
                render={
                  <Button
                    variant="ghost"
                    className="gap-2 text-sm text-muted-foreground hover:text-destructive md:text-base"
                  >
                    <Trash2 className="size-4" />{" "}
                    <span className="hidden sm:inline">Clear Basket</span>
                    <span className="sm:hidden">Clear</span>
                  </Button>
                }
              />
              <AlertDialogContent>
                <AlertDialogHeader>
                  <AlertDialogTitle>Are you absolutely sure?</AlertDialogTitle>
                  <AlertDialogDescription>
                    This will remove all items from your basket. This action
                    cannot be undone.
                  </AlertDialogDescription>
                </AlertDialogHeader>
                <AlertDialogFooter>
                  <AlertDialogCancel>Cancel</AlertDialogCancel>
                  <AlertDialogAction
                    onClick={onClearBasket}
                    className="bg-destructive text-destructive-foreground"
                  >
                    Clear Basket
                  </AlertDialogAction>
                </AlertDialogFooter>
              </AlertDialogContent>
            </AlertDialog>
          )}
        </div>
      </div>
    </div>
  );
}
