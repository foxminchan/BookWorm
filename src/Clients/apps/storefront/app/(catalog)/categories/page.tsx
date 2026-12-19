import { Suspense } from "react";

import type { Metadata } from "next";
import { connection } from "next/server";

import { HydrationBoundary, dehydrate } from "@tanstack/react-query";

import { categoryQueries } from "@workspace/api-hooks/catalog/queries";
import { createMetadata } from "@workspace/seo/metadata";
import { getQueryClient } from "@workspace/storefront-shell/lib/query-client";

import { APP_CONFIG } from "@/config/app-config";
import { env } from "@/env.mjs";
import CategoriesPageClient from "@/features/catalog/categories/categories-page-client";
import { getCachedCategories } from "@/lib/cached-catalog";

import CategoriesLoading from "./loading";

const appUrl = env.NEXT_PUBLIC_APP_URL || APP_CONFIG.defaultUrl;
const categoriesUrl = `${appUrl}/categories`;

export const metadata: Metadata = createMetadata({
  title: "Categories",
  description:
    "Explore book categories across fiction, non-fiction, design, science, and more at BookWorm.",
  baseUrl: appUrl,
  openGraph: {
    url: categoriesUrl,
  },
  alternates: {
    canonical: categoriesUrl,
  },
});

async function CategoriesContent() {
  await connection();
  const queryClient = getQueryClient();

  try {
    await queryClient.query({
      queryKey: categoryQueries.list().queryKey,
      queryFn: () => getCachedCategories(),
    });
  } catch (error) {
    console.error("Failed to prefetch categories:", error);
  }

  return (
    <HydrationBoundary state={dehydrate(queryClient)}>
      <CategoriesPageClient />
    </HydrationBoundary>
  );
}

export default function CategoriesPage() {
  return (
    <Suspense fallback={<CategoriesLoading />}>
      <CategoriesContent />
    </Suspense>
  );
}
