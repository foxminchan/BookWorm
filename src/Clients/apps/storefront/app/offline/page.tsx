import type { Metadata } from "next";

import { StorefrontOffline } from "@workspace/storefront-shell/components/offline";

export const metadata: Metadata = {
  title: "Offline",
  description: "You are currently offline.",
  robots: {
    index: false,
    follow: false,
  },
};

export default function OfflinePage() {
  return <StorefrontOffline />;
}
