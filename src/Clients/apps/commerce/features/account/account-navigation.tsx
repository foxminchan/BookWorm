import Link from "next/link";

import { ChevronRight } from "lucide-react";

import { STOREFRONT_ACCOUNT_SECTIONS } from "@workspace/storefront-shell/config/nav-config";

export default function AccountNavigation() {
  return (
    <div className="divide-y divide-border/40 overflow-hidden rounded-lg border border-border/40">
      {STOREFRONT_ACCOUNT_SECTIONS.map((item) => (
        <Link key={item.href} href={item.href} className="block">
          <div className="flex items-center justify-between p-4 transition-colors hover:bg-secondary/20">
            <span className="font-medium">{item.label}</span>
            <ChevronRight className="size-4 text-muted-foreground" />
          </div>
        </Link>
      ))}
    </div>
  );
}
