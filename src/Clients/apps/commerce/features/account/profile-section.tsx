import { User } from "lucide-react";

import type { Buyer } from "@workspace/types/ordering/buyers";

type ProfileSectionProps = {
  buyer: Buyer;
};

export default function ProfileSection({
  buyer,
}: Readonly<ProfileSectionProps>) {
  return (
    <div className="rounded-lg border border-border/40 p-6">
      <div className="mb-6 flex items-center gap-4">
        <div className="flex size-16 items-center justify-center rounded-full bg-primary/10">
          <User className="size-8 text-primary" />
        </div>
        <div>
          <h3 className="font-serif text-xl font-semibold">
            {buyer.name || "No Name"}
          </h3>
        </div>
      </div>
    </div>
  );
}
