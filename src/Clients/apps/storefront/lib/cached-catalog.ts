import { cacheLife, cacheTag } from "next/cache";

import authorsApiClient from "@workspace/api-client/catalog/authors";
import booksApiClient from "@workspace/api-client/catalog/books";
import categoriesApiClient from "@workspace/api-client/catalog/categories";
import publishersApiClient from "@workspace/api-client/catalog/publishers";
import feedbacksApiClient from "@workspace/api-client/rating/feedbacks";
import type { ListBooksQuery } from "@workspace/types/catalog/books";
import type { ListFeedbacksQuery } from "@workspace/types/rating";

/**
 * Fetches books with a `minutes` Next.js cache lifetime tagged `"books"`.
 * @param params - Optional catalog filter, search, sort, and pagination parameters.
 * @returns The paginated books response.
 */
export async function getCachedBooks(params?: ListBooksQuery) {
  "use cache";
  cacheLife("minutes");
  cacheTag("books");
  return await booksApiClient.list(params);
}

/**
 * Fetches a single book with a `minutes` cache lifetime tagged `"books"` and `"book-{id}"`.
 * @param id - The book identifier.
 * @returns The requested book details.
 */
export async function getCachedBook(id: string) {
  "use cache";
  cacheLife("minutes");
  cacheTag("books", `book-${id}`);
  return await booksApiClient.get(id);
}

/**
 * Fetches categories with an `hours` cache lifetime tagged `"categories"`.
 * @returns The list of catalog categories.
 */
export async function getCachedCategories() {
  "use cache";
  cacheLife("hours");
  cacheTag("categories");
  return await categoriesApiClient.list();
}

/**
 * Fetches publishers with an `hours` cache lifetime tagged `"publishers"`.
 * @returns The list of catalog publishers.
 */
export async function getCachedPublishers() {
  "use cache";
  cacheLife("hours");
  cacheTag("publishers");
  return await publishersApiClient.list();
}

/**
 * Fetches authors with an `hours` cache lifetime tagged `"authors"`.
 * @returns The list of catalog authors.
 */
export async function getCachedAuthors() {
  "use cache";
  cacheLife("hours");
  cacheTag("authors");
  return await authorsApiClient.list();
}

/**
 * Fetches book feedbacks with a `minutes` cache lifetime tagged `"feedbacks-{bookId}"`.
 * @param params - Feedback query parameters including `bookId`.
 * @returns The paginated feedbacks response.
 */
export async function getCachedFeedbacks(params: ListFeedbacksQuery) {
  "use cache";
  cacheLife("minutes");
  cacheTag(`feedbacks-${params.bookId}`);
  return await feedbacksApiClient.list(params);
}
