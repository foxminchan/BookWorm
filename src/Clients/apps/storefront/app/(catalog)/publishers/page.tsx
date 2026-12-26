import { Suspense } from "react";

import type { Metadata } from "next";
import { connection } from "next/server";

import { dehydrate, HydrationBoundary } from "@tanstack/react-query";

import { publisherQueries } from "@workspace/api-hooks/catalog/queries";
import { createMetadata } from "@workspace/seo/metadata";
import { getQueryClient } from "@workspace/storefront-shell/lib/query-client";

import { APP_CONFIG } from "@/config/app-config";
import { env } from "@/env.mjs";
import PublishersPageClient from "@/features/catalog/publishers/publishers-page-client";
import { getCachedPublishers } from "@/lib/cached-catalog";

import PublishersLoading from "./loading";

const appUrl = env.NEXT_PUBLIC_APP_URL || APP_CONFIG.defaultUrl;
const publishersUrl = `${appUrl}/publishers`;

export const metadata: Metadata = createMetadata({
  title: "Publishers",
  description:
    "Discover independent and renowned book publishers featured in the BookWorm catalog.",
  baseUrl: appUrl,
  openGraph: {
    url: publishersUrl,
  },
  alternates: {
    canonical: publishersUrl,
  },
});

async function PublishersContent() {
  await connection();
  const queryClient = getQueryClient();

  try {
    await queryClient.query({
      queryKey: publisherQueries.list().queryKey,
      queryFn: () => getCachedPublishers(),
    });
  } catch (error) {
    console.error("Failed to prefetch publishers:", error);
  }

  return (
    <HydrationBoundary state={dehydrate(queryClient)}>
      <PublishersPageClient />
    </HydrationBoundary>
  );
}

export default function PublishersPage() {
  return (
    <Suspense fallback={<PublishersLoading />}>
      <PublishersContent />
    </Suspense>
  );
}
