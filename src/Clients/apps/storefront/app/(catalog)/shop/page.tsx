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

type ShopSearchParams = {
  category?: string;
  publisher?: string;
  author?: string;
  search?: string;
  page?: string;
  sort?: string;
  minPrice?: string;
  maxPrice?: string;
};

type ShopPageProps = {
  searchParams: Promise<ShopSearchParams>;
};

async function resolveShopMetadataText(
  params: ShopSearchParams,
  currentPage: number,
): Promise<{ title: string; description: string; keywords: string[] }> {
  let title = "Shop Books";
  let description =
    "Browse our curated collection of books across various genres and categories.";
  const keywords = ["books", "online bookstore", "buy books", "literature"];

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

  return { title, description, keywords };
}

async function checkHasNextPage(
  params: ShopSearchParams,
  currentPage: number,
  minPrice: number,
  maxPrice: number,
  sortParams: ReturnType<typeof getShopSortParams>,
): Promise<boolean> {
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
    return (booksData?.totalCount ?? 0) > currentPage * SHOP_ITEMS_PER_PAGE;
  } catch {
    return false;
  }
}

function buildPaginationUrls(
  url: string,
  queryString: string,
  currentPage: number,
  hasNextPage: boolean,
): { prevUrl?: string; nextUrl?: string } {
  const searchParamsObj = new URLSearchParams(queryString);
  const prevParams = new URLSearchParams(searchParamsObj);
  const nextParams = new URLSearchParams(searchParamsObj);

  let prevUrl: string | undefined;
  if (currentPage > 1) {
    if (currentPage === 2) {
      prevParams.delete("page");
    } else {
      prevParams.set("page", String(currentPage - 1));
    }
    const prevQuery = prevParams.toString();
    prevUrl = prevQuery ? `${url}?${prevQuery}` : url;
  }

  nextParams.set("page", String(currentPage + 1));
  const nextUrl = hasNextPage ? `${url}?${nextParams.toString()}` : undefined;

  return { prevUrl, nextUrl };
}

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
