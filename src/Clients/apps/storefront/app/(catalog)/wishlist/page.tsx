import type { Metadata } from "next";

import WishlistPageClient from "@/features/wishlist/wishlist-page-client";

export const metadata: Metadata = {
  title: "Wishlist",
  description: "Books you have saved to read or buy later.",
  robots: {
    index: false,
    follow: false,
  },
};

export default function WishlistPage() {
  return <WishlistPageClient />;
}
