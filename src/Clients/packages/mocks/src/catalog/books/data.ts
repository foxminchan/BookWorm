import type { Author } from "@workspace/types/catalog/authors";
import type { Book } from "@workspace/types/catalog/books";

import booksData from "../../data/books.json";
import { mockAuthors } from "../authors/data";
import { mockCategories } from "../categories/data";
import { mockPublishers } from "../publishers/data";

export const mockBooks: Book[] = booksData.map((book, index) => {
  const { categoryId, publisherId, authorIds, ...bookData } = book;

  const category = mockCategories.find((c) => c.id === categoryId) ?? null;
  const publisher = mockPublishers.find((p) => p.id === publisherId) ?? null;
  const authors = authorIds
    .map((authorId) => mockAuthors.find((a) => a.id === authorId))
    .filter((author): author is Author => author !== undefined);

  return {
    ...bookData,
    status: bookData.status as "InStock" | "OutOfStock",
    stockQuantity: bookData.status === "OutOfStock" ? 0 : 100,
    category,
    publisher,
    authors,
    averageRating: ((index * 7 + 13) % 50) / 10,
    totalReviews: (index * 137 + 42) % 2000,
    version: 1,
  };
});

export const booksStore = {
  books: [...mockBooks],

  list(query?: {
    pageIndex?: number;
    pageSize?: number;
    searchTerm?: string;
    categoryId?: string[];
    publisherId?: string[];
    authorIds?: string[];
    minPrice?: number;
    maxPrice?: number;
    orderBy?: string;
    isDescending?: boolean;
  }): {
    items: Book[];
    pageIndex: number;
    pageSize: number;
    totalCount: number;
    totalPages: number;
    hasPreviousPage: boolean;
    hasNextPage: boolean;
  } {
    let filtered = [...this.books];

    if (query?.searchTerm) {
      const term = query.searchTerm.toLowerCase();
      filtered = filtered.filter(
        (book) =>
          book.name?.toLowerCase().includes(term) ||
          book.description?.toLowerCase().includes(term),
      );
    }

    if (query?.categoryId?.length) {
      filtered = filtered.filter(
        (book) =>
          book.category?.id !== undefined &&
          query.categoryId!.includes(book.category.id),
      );
    }

    if (query?.publisherId?.length) {
      filtered = filtered.filter(
        (book) =>
          book.publisher?.id !== undefined &&
          query.publisherId!.includes(book.publisher.id),
      );
    }

    if (query?.authorIds?.length) {
      filtered = filtered.filter((book) =>
        book.authors?.some((a) => query.authorIds!.includes(a.id)),
      );
    }

    if (query?.minPrice !== undefined) {
      const min = query.minPrice;
      filtered = filtered.filter(
        (book) => (book.priceSale ?? book.price) >= min,
      );
    }

    if (query?.maxPrice !== undefined) {
      const max = query.maxPrice;
      filtered = filtered.filter(
        (book) => (book.priceSale ?? book.price) <= max,
      );
    }

    if (query?.orderBy) {
      const dir = query.isDescending ? -1 : 1;
      filtered.sort((a, b) => {
        switch (query.orderBy) {
          case "price":
            return ((a.priceSale ?? a.price) - (b.priceSale ?? b.price)) * dir;
          case "averageRating":
            return ((a.averageRating ?? 0) - (b.averageRating ?? 0)) * dir;
          case "name":
          default:
            return (a.name ?? "").localeCompare(b.name ?? "") * dir;
        }
      });
    }

    const pageIndex = query?.pageIndex ?? 1;
    const pageSize = query?.pageSize ?? 10;
    const totalCount = filtered.length;
    const totalPages = Math.ceil(totalCount / pageSize);
    const startIndex = (pageIndex - 1) * pageSize;
    const items = filtered.slice(startIndex, startIndex + pageSize);

    return {
      items,
      pageIndex,
      pageSize,
      totalCount,
      totalPages,
      hasPreviousPage: pageIndex > 1,
      hasNextPage: pageIndex < totalPages,
    };
  },

  get(id: string): Book | undefined {
    return this.books.find((book) => book.id === id);
  },

  create(data: {
    id?: string;
    name: string;
    description: string;
    price: number;
    priceSale?: number | null;
    categoryId: string;
    publisherId: string;
    authorIds: string[];
  }): string {
    const newId = data.id || crypto.randomUUID();
    const category =
      mockCategories.find((c) => c.id === data.categoryId) ?? null;
    const publisher =
      mockPublishers.find((p) => p.id === data.publisherId) ?? null;
    const authors = data.authorIds
      .map((authorId) => mockAuthors.find((a) => a.id === authorId))
      .filter((author): author is Author => author !== undefined);

    this.books.unshift({
      id: newId,
      name: data.name,
      description: data.description,
      imageUrl: null,
      price: data.price,
      priceSale: data.priceSale ?? null,
      status: "InStock",
      stockQuantity: 100,
      category,
      publisher,
      authors,
      averageRating: 0,
      totalReviews: 0,
      version: 1,
    });
    return newId;
  },

  update(data: {
    id: string;
    name: string;
    description: string;
    price: number;
    priceSale?: number | null;
    stockQuantity?: number;
    categoryId: string;
    publisherId: string;
    authorIds: string[];
  }): boolean {
    const index = this.books.findIndex((book) => book.id === data.id);
    if (index === -1) return false;

    const existingBook = this.books[index]!;
    const stockQuantity =
      data.stockQuantity ?? existingBook.stockQuantity ?? 100;
    const category =
      mockCategories.find((c) => c.id === data.categoryId) ?? null;
    const publisher =
      mockPublishers.find((p) => p.id === data.publisherId) ?? null;
    const authors = data.authorIds
      .map((authorId) => mockAuthors.find((a) => a.id === authorId))
      .filter((author): author is Author => author !== undefined);

    this.books[index] = {
      id: data.id,
      name: data.name,
      description: data.description,
      imageUrl: existingBook.imageUrl,
      price: data.price,
      priceSale: data.priceSale ?? null,
      status: stockQuantity === 0 ? "OutOfStock" : "InStock",
      stockQuantity,
      category,
      publisher,
      authors,
      averageRating: existingBook.averageRating,
      totalReviews: existingBook.totalReviews,
      version: (existingBook.version ?? 1) + 1,
    };
    return true;
  },

  delete(id: string): boolean {
    const index = this.books.findIndex((book) => book.id === id);
    if (index === -1) return false;

    this.books.splice(index, 1);
    return true;
  },

  reset(): void {
    this.books = [...mockBooks];
  },
};
