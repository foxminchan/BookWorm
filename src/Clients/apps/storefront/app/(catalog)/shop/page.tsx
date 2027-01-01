import { Suspense } from "react";

import type { Metadata } from "next";
import { connection } from "next/server";

import { dehydrate, HydrationBoundary } from "@tanstack/react-query";

import {
  authorQueries,
  bookQueries,
  categoryQueries,
  publisherQueries,
} from "@workspace/api-hooks/catalog/queries";
import { getQueryClient } from "@workspace/storefront-shell/lib/query-client";

import { APP_CONFIG, SHOP_ITEMS_PER_PAGE } from "@/config/app-config";
import { env } from "@/env.mjs";
import {
  buildPaginationUrls,
  checkHasNextPage,
  resolveShopMetadataText,
} from "@/features/catalog/shop/shop-metadata";
import ShopPageClient from "@/features/catalog/shop/shop-page-client";
import {
  parsePageNumber,
  parsePriceRange,
  type ShopSearchParams,
} from "@/features/catalog/shop/shop-search-params";
import {
  getCachedAuthors,
  getCachedBooks,
  getCachedCategories,
  getCachedPublishers,
} from "@/lib/cached-catalog";
import { getShopSortParams } from "@/lib/pattern";
import { buildQueryString } from "@/lib/seo";

import ShopLoading from "./loading";

type ShopPageProps = {
  searchParams: Promise<ShopSearchParams>;
};

/**
 * Generates metadata for filtered and search result shop pages.
 * @param props - Route props containing the async `searchParams` promise.
 * @param props.searchParams - Active shop query parameters (filters, search, sort, page).
 * @returns Next.js `Metadata` with canonical URL, pagination links, and indexing rules.
 */
export async function generateMetadata({
  searchParams,
}: ShopPageProps): Promise<Metadata> {
  const params = await searchParams;
  const url = `${env.NEXT_PUBLIC_APP_URL || APP_CONFIG.defaultUrl}/shop`;
  const currentPage = parsePageNumber(params.page);
  const sortBy = params.sort ?? "name";
  const sortParams = getShopSortParams(sortBy);
  const { minPrice, maxPrice } = parsePriceRange(
    params.minPrice,
    params.maxPrice,
  );

  const { title, description, keywords } = await resolveShopMetadataText(
    params,
    currentPage,
  );

  // Build canonical URL with normalized query params (excluding sort)
  const queryString = buildQueryString({
    category: params.category,
    publisher: params.publisher,
    author: params.author,
    search: params.search,
    page: currentPage > 1 ? String(currentPage) : undefined,
  });

  const canonicalUrl = queryString ? `${url}?${queryString}` : url;
  const hasNextPage = await checkHasNextPage(
    params,
    currentPage,
    minPrice,
    maxPrice,
    sortParams,
  );
  const { prevUrl, nextUrl } = buildPaginationUrls(
    url,
    queryString,
    currentPage,
    hasNextPage,
  );
  const shouldIndex = currentPage === 1 && !params.search;

  return {
    title,
    description,
    keywords,
    openGraph: {
      type: "website",
      title: `${title} | ${APP_CONFIG.name}`,
      description,
      url: canonicalUrl,
      siteName: APP_CONFIG.name,
      locale: "en_US",
    },
    twitter: {
      card: "summary",
      title: `${title} | ${APP_CONFIG.name}`,
      description,
    },
    alternates: {
      canonical: canonicalUrl,
    },
    pagination: {
      ...(prevUrl && { previous: prevUrl }),
      ...(nextUrl && { next: nextUrl }),
    },
    robots: {
      index: shouldIndex, // Only index first non-search page to avoid duplicate content
      follow: true,
      googleBot: {
        index: shouldIndex,
        follow: true,
        "max-video-preview": -1,
        "max-image-preview": "large",
        "max-snippet": -1,
      },
    },
  };
}

async function ShopContent({ searchParams }: Readonly<ShopPageProps>) {
  await connection();
  const params = await searchParams;
  const queryClient = getQueryClient();

  const currentPage = parsePageNumber(params.page);
  const sortBy = params.sort ?? "name";
  const sortParams = getShopSortParams(sortBy);
  const { minPrice, maxPrice } = parsePriceRange(
    params.minPrice,
    params.maxPrice,
  );

  const bookListParams = {
    pageIndex: currentPage,
    pageSize: SHOP_ITEMS_PER_PAGE,
    categoryId: params.category ? [params.category] : undefined,
    publisherId: params.publisher ? [params.publisher] : undefined,
    authorIds: params.author ? [params.author] : undefined,
    search: params.search,
    minPrice,
    maxPrice,
    orderBy: sortParams.orderBy,
    isDescending: sortParams.isDescending,
  };

  // Prefetch all necessary data in parallel
  try {
    await Promise.all([
      queryClient.query({
        queryKey: bookQueries.list(bookListParams).queryKey,
        queryFn: () => getCachedBooks(bookListParams),
      }),
      queryClient.query({
        queryKey: categoryQueries.list().queryKey,
        queryFn: () => getCachedCategories(),
      }),
      queryClient.query({
        queryKey: publisherQueries.list().queryKey,
        queryFn: () => getCachedPublishers(),
      }),
      queryClient.query({
        queryKey: authorQueries.list().queryKey,
        queryFn: () => getCachedAuthors(),
      }),
    ]);
  } catch (error) {
    console.error("Failed to prefetch shop data:", error);
  }

  return (
    <HydrationBoundary state={dehydrate(queryClient)}>
      <ShopPageClient />
    </HydrationBoundary>
  );
}

export default function ShopPage({ searchParams }: Readonly<ShopPageProps>) {
  return (
    <Suspense fallback={<ShopLoading />}>
      <ShopContent searchParams={searchParams} />
    </Suspense>
  );
}
