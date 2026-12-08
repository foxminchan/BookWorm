import { Suspense } from "react";

import type { Metadata } from "next";
import { connection } from "next/server";

import { HydrationBoundary, dehydrate } from "@tanstack/react-query";

import {
  authorQueries,
  bookQueries,
  categoryQueries,
  publisherQueries,
} from "@workspace/api-hooks/catalog/queries";
import { PRICE_RANGE } from "@workspace/utils/constants";

import { APP_CONFIG, SHOP_ITEMS_PER_PAGE } from "@/config/app-config";
import { env } from "@/env.mjs";
import ShopPageClient from "@/features/catalog/shop/shop-page-client";
import {
  getCachedAuthors,
  getCachedBooks,
  getCachedCategories,
  getCachedPublishers,
} from "@/lib/cached-catalog";
import { getShopSortParams } from "@/lib/pattern";
import { getQueryClient } from "@/lib/query-client";
import { buildQueryString } from "@/lib/seo";

import ShopLoading from "./loading";

function parsePageNumber(page: string | undefined): number {
  const parsed = Number.parseInt(page ?? "1", 10);
  return Number.isNaN(parsed) || parsed < 1 ? 1 : parsed;
}

function parsePrice(value: string | undefined, fallback: number): number {
  if (!value) return fallback;
  const parsed = Number.parseInt(value, 10);
  if (Number.isNaN(parsed)) return fallback;
  return Math.min(PRICE_RANGE.max, Math.max(PRICE_RANGE.min, parsed));
}

function parsePriceRange(
  minParam: string | undefined,
  maxParam: string | undefined,
): { minPrice: number; maxPrice: number } {
  const min = parsePrice(minParam, PRICE_RANGE.min);
  const max = parsePrice(maxParam, PRICE_RANGE.max);
  return min <= max
    ? { minPrice: min, maxPrice: max }
    : { minPrice: max, maxPrice: min };
}

type ShopPageProps = {
  searchParams: Promise<{
    category?: string;
    publisher?: string;
    author?: string;
    search?: string;
    page?: string;
    sort?: string;
    minPrice?: string;
    maxPrice?: string;
  }>;
};

/**
 * Generates dynamic metadata for shop page based on filters.
 * Optimizes SEO for filtered and search result pages.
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

  let title = "Shop Books";
  let description =
    "Browse our curated collection of books across various genres and categories.";
  const keywords = ["books", "online bookstore", "buy books", "literature"];

  // Customize metadata based on filters
  if (params.search) {
    title = `Search: "${params.search}"`;
    description = `Search results for "${params.search}" in our book collection.`;
    keywords.push(params.search);
  } else if (params.category) {
    const categories = await getCachedCategories();
    const category = categories.find((c) => c.id === params.category);
    if (category) {
      title = `${category.name} Books`;
      description = `Explore our collection of ${category.name} books. Find your next great read in this category.`;
      keywords.push(category.name ?? "Unknown Category");
    }
  }

  if (currentPage > 1) {
    title = `${title} - Page ${currentPage}`;
  }

  // Build canonical URL with normalized query params (excluding sort)
  const queryString = buildQueryString({
    category: params.category,
    publisher: params.publisher,
    author: params.author,
    search: params.search,
    page: currentPage > 1 ? String(currentPage) : undefined,
  });

  const canonicalUrl = queryString ? `${url}?${queryString}` : url;

  // Check if a next page exists before emitting rel="next"
  let hasNextPage: boolean;
  try {
    const booksData = await getCachedBooks({
      pageIndex: currentPage,
      pageSize: SHOP_ITEMS_PER_PAGE,
      categoryId: params.category,
      publisherId: params.publisher,
      authorId: params.author,
      search: params.search,
      minPrice,
      maxPrice,
      orderBy: sortParams.orderBy,
      isDescending: sortParams.isDescending,
    });
    hasNextPage =
      (booksData?.totalCount ?? 0) > currentPage * SHOP_ITEMS_PER_PAGE;
  } catch {
    hasNextPage = false;
  }

  // Generate prev/next pagination links
  const searchParamsObj = new URLSearchParams(queryString);
  const prevParams = new URLSearchParams(searchParamsObj);
  const nextParams = new URLSearchParams(searchParamsObj);

  if (currentPage > 1) {
    if (currentPage === 2) {
      prevParams.delete("page");
    } else {
      prevParams.set("page", String(currentPage - 1));
    }
  }
  nextParams.set("page", String(currentPage + 1));

  const prevQuery = prevParams.toString();
  const prevUrl =
    currentPage > 1 ? (prevQuery ? `${url}?${prevQuery}` : url) : undefined;
  const nextUrl = hasNextPage ? `${url}?${nextParams.toString()}` : undefined;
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
    categoryId: params.category,
    publisherId: params.publisher,
    authorId: params.author,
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
