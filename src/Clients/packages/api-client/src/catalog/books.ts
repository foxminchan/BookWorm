import type {
  Book,
  CreateBookRequest,
  ListBooksQuery,
  StockAlertStatus,
  UpdateBookRequest,
} from "@workspace/types/catalog/books";
import type { PagedResult } from "@workspace/types/shared";

import {
  apiClient,
  type ConditionalResponse,
  getHeaderValue,
  HttpHeaders,
} from "../client";
import type ApiClient from "../client";
import { API_ENDPOINTS } from "../endpoints";
import {
  deleteBookEndpoint,
  getStockAlertStatusEndpoint,
  subscribeStockAlertEndpoint,
  unsubscribeStockAlertEndpoint,
} from "../generated/catalog/sdk.gen";

class BooksApiClient {
  private readonly client: ApiClient;

  constructor() {
    this.client = apiClient;
  }

  public async list(
    query?: ListBooksQuery,
    signal?: AbortSignal,
  ): Promise<PagedResult<Book>> {
    const response = await this.client.query<Book[]>(
      API_ENDPOINTS.catalog.books.root,
      query ?? {},
      signal ? { signal } : undefined,
    );

    return {
      items: response.data,
      totalCount: Number(
        getHeaderValue(response.headers, HttpHeaders.PaginationCount) || 0,
      ),
      link: getHeaderValue(response.headers, HttpHeaders.Link),
    };
  }

  public async get(id: string, signal?: AbortSignal): Promise<Book> {
    const response = await this.client.get<Book>(
      API_ENDPOINTS.catalog.books.byId(id),
      signal ? { signal } : undefined,
    );
    return response.data;
  }

  public async similar(
    id: string,
    limit = 4,
    signal?: AbortSignal,
  ): Promise<Book[]> {
    const response = await this.client.get<Book[]>(
      API_ENDPOINTS.catalog.books.similar(id),
      {
        searchParams: { limit },
        ...(signal ? { signal } : undefined),
      },
    );
    return response.data;
  }

  public async getConditional(
    id: string,
    options?: { ifNoneMatch?: string; signal?: AbortSignal },
  ): Promise<ConditionalResponse<Book>> {
    return this.client.getConditional<Book>(
      API_ENDPOINTS.catalog.books.byId(id),
      options,
    );
  }

  private buildFormData(
    request: CreateBookRequest | UpdateBookRequest,
  ): FormData {
    const formData = new FormData();

    if ("id" in request) {
      formData.append("id", request.id);
    }

    formData.append("name", request.name);
    formData.append("description", request.description);
    formData.append("price", request.price.toString());

    if (request.priceSale !== null && request.priceSale !== undefined) {
      formData.append("priceSale", request.priceSale.toString());
    }

    if ("stockQuantity" in request && request.stockQuantity !== undefined) {
      formData.append("stockQuantity", request.stockQuantity.toString());
    }

    formData.append("categoryId", request.categoryId);
    formData.append("publisherId", request.publisherId);

    for (const authorId of request.authorIds) {
      formData.append("authorIds", authorId);
    }

    if (request.image) {
      formData.append("image", request.image);
    }

    if ("isRemoveImage" in request && request.isRemoveImage) {
      formData.append("isRemoveImage", "true");
    }

    return formData;
  }

  public async create(request: CreateBookRequest): Promise<string> {
    const response = await this.client.post<string>(
      API_ENDPOINTS.catalog.books.root,
      this.buildFormData(request),
    );
    return response.data;
  }

  public async update(
    request: UpdateBookRequest,
    options?: { ifMatch?: string },
  ): Promise<void> {
    const headers = new Headers();

    if (options?.ifMatch) {
      headers.set(HttpHeaders.IfMatch, options.ifMatch);
    }

    await this.client.put<void>(
      API_ENDPOINTS.catalog.books.root,
      this.buildFormData(request),
      {
        headers,
      },
    );
  }

  public async delete(id: string): Promise<void> {
    await deleteBookEndpoint({ path: { id }, throwOnError: true });
  }

  public async getStockAlertStatus(
    id: string,
    signal?: AbortSignal,
  ): Promise<StockAlertStatus> {
    const { data } = await getStockAlertStatusEndpoint({
      path: { id },
      signal,
      throwOnError: true,
    });
    return data as StockAlertStatus;
  }

  public async subscribeStockAlert(id: string): Promise<void> {
    await subscribeStockAlertEndpoint({ path: { id }, throwOnError: true });
  }

  public async unsubscribeStockAlert(id: string): Promise<void> {
    await unsubscribeStockAlertEndpoint({ path: { id }, throwOnError: true });
  }
}

export default new BooksApiClient();
