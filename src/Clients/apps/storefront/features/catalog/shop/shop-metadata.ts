import { SHOP_ITEMS_PER_PAGE } from "@/config/app-config";
import { getCachedBooks, getCachedCategories } from "@/lib/cached-catalog";
import type { getShopSortParams } from "@/lib/pattern";

import type { ShopSearchParams } from "./shop-search-params";

export async function resolveShopMetadataText(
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

export async function checkHasNextPage(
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
      categoryId: params.category ? [params.category] : undefined,
      publisherId: params.publisher ? [params.publisher] : undefined,
      authorIds: params.author ? [params.author] : undefined,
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

export function buildPaginationUrls(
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
