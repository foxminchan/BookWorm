import ky, {
  type KyInstance,
  type Options,
  type ResponsePromise,
  type SearchParamsOption,
  isHTTPError,
} from "ky";

import apiConfig, { type ApiClientConfig } from "./config";
import { HttpHeaders } from "./headers";

export { HTTPError } from "ky";
export { HttpHeaders } from "./headers";

const DEFAULT_MAX_RETRIES = Number(process.env.NEXT_PUBLIC_MAX_RETRIES) || 2;
const MAX_RETRY_AFTER_MS = 60_000;

/**
 * A function that resolves the current access token, or `null` if unavailable.
 * May be synchronous or asynchronous — the request hook awaits the result.
 * Used by the `beforeRequest` hook to attach `Authorization: Bearer <token>`.
 */
export type AccessTokenProvider = () => Promise<string | null> | string | null;

export type ConditionalResponse<T> =
  | { data: T; etag?: string; notModified: false }
  | { data: null; etag?: string; notModified: true };

export type NextFetchRequestConfig = {
  revalidate?: number | false;
  tags?: string[];
};

export type ApiResponse<T> = {
  data: T;
  status: number;
  headers: Headers;
};

export type ApiRequestOptions = Omit<
  Options,
  "prefixUrl" | "baseUrl" | "body" | "json" | "method"
> & {
  next?: NextFetchRequestConfig;
};

export function formatETag(version?: number | null): string | undefined {
  if (version === undefined || version === null || !Number.isFinite(version)) {
    return undefined;
  }

  return `"${version}"`;
}

export function getHeaderValue(
  headers: Headers,
  name: string,
): string | undefined {
  return headers.get(name)?.trim() || undefined;
}

function extractETag(headers: Headers): string | undefined {
  return getHeaderValue(headers, HttpHeaders.ETag);
}

async function parseResponseData<T>(response: Response): Promise<T> {
  if (
    response.status === 204 ||
    response.status === 205 ||
    response.status === 304
  ) {
    return undefined as T;
  }

  const text = await response.text();
  if (!text) {
    return undefined as T;
  }

  try {
    return JSON.parse(text) as T;
  } catch {
    return text as T;
  }
}

function hasHeader(headers: Options["headers"], name: string): boolean {
  if (!headers) {
    return false;
  }

  if (headers instanceof Headers) {
    return headers.has(name);
  }

  const target = name.toLowerCase();
  const entries = Array.isArray(headers) ? headers : Object.entries(headers);
  return entries.some(
    ([key, value]) => key.toLowerCase() === target && Boolean(value),
  );
}

export function isPreconditionFailedError(error: unknown): boolean {
  return isHTTPError(error) && error.response.status === 412;
}

export type ProblemDetails = {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
};

export async function parseProblemDetails(
  error: unknown,
): Promise<ProblemDetails | null> {
  if (!isHTTPError(error)) {
    return null;
  }

  try {
    const data = await error.response.clone().json();
    return data && typeof data === "object" ? (data as ProblemDetails) : null;
  } catch {
    return null;
  }
}

export async function getProblemDetailsMessage(
  error: unknown,
  fallback: string,
): Promise<string> {
  const problem = await parseProblemDetails(error);
  if (problem?.detail) {
    return problem.detail;
  }

  if (problem?.title) {
    return problem.title;
  }

  return fallback;
}

export default class ApiClient {
  private readonly client: KyInstance;
  private tokenProvider: AccessTokenProvider | null = null;

  constructor(
    config: Partial<ApiClientConfig> = apiConfig,
    maxRetries = DEFAULT_MAX_RETRIES,
  ) {
    const baseClient = ky.create({
      ...apiConfig,
      retry: {
        limit: maxRetries,
        maxRetryAfter: MAX_RETRY_AFTER_MS,
        jitter: true,
      },
      hooks: {
        beforeRequest: [
          async ({ request }) => {
            const token = await this.tokenProvider?.();
            if (token) {
              request.headers.set(HttpHeaders.Authorization, `Bearer ${token}`);
            }
          },
        ],
      },
    });

    this.client = config === apiConfig ? baseClient : baseClient.extend(config);
  }

  /**
   * Register a provider function that returns the current access token.
   * The provider may be sync or async — the `beforeRequest` hook awaits the result.
   * Called on every request to attach the Bearer header.
   */
  public setTokenProvider(provider: AccessTokenProvider): void {
    if (typeof window === "undefined") {
      return;
    }

    this.tokenProvider = provider;
  }

  public getKyInstance(): KyInstance {
    return this.client;
  }

  public async getAccessToken(): Promise<string | null> {
    return (await this.tokenProvider?.()) ?? null;
  }

  private async toApiResponse<T>(
    responsePromise: ResponsePromise<T>,
  ): Promise<ApiResponse<T>> {
    const response = await responsePromise;
    const data = await parseResponseData<T>(response);
    return {
      data,
      status: response.status,
      headers: response.headers,
    };
  }

  private buildPayloadOptions(
    data?: unknown,
    options?: ApiRequestOptions,
  ): Options | undefined {
    if (data === undefined) {
      return options;
    }

    if (data instanceof FormData) {
      return {
        ...options,
        body: data,
      };
    }

    return {
      ...options,
      json: data,
    };
  }

  public get<T>(
    url: string,
    options?: ApiRequestOptions,
  ): Promise<ApiResponse<T>> {
    return this.toApiResponse(this.client.get<T>(url, options));
  }

  public async getConditional<T>(
    url: string,
    options?: {
      ifNoneMatch?: string;
      searchParams?: SearchParamsOption;
      signal?: AbortSignal;
      cache?: RequestCache;
      next?: NextFetchRequestConfig;
      timeout?: number | false;
    },
  ): Promise<ConditionalResponse<T>> {
    const headers = new Headers({
      [HttpHeaders.CacheControl]: "no-cache",
    });

    if (options?.ifNoneMatch) {
      headers.set(HttpHeaders.IfNoneMatch, options.ifNoneMatch);
    }

    const response = await this.get<T>(url, {
      searchParams: options?.searchParams,
      headers,
      signal: options?.signal,
      cache: options?.cache,
      next: options?.next,
      timeout: options?.timeout,
      throwHttpErrors: (status) => status !== 304,
    });

    const etag = extractETag(response.headers);

    if (response.status === 304) {
      return { data: null, etag, notModified: true };
    }

    return { data: response.data, etag, notModified: false };
  }

  public query<T>(
    url: string,
    data?: unknown,
    options?: ApiRequestOptions,
  ): Promise<ApiResponse<T>> {
    return this.toApiResponse(
      this.client.query<T>(url, this.buildPayloadOptions(data, options)),
    );
  }

  public post<T>(
    url: string,
    data?: unknown,
    options?: ApiRequestOptions,
  ): Promise<ApiResponse<T>> {
    const postOptions = hasHeader(options?.headers, HttpHeaders.RequestId)
      ? { ...options, retry: { methods: ["post"] } }
      : options;

    return this.toApiResponse(
      this.client.post<T>(url, this.buildPayloadOptions(data, postOptions)),
    );
  }

  public put<T>(
    url: string,
    data?: unknown,
    options?: ApiRequestOptions,
  ): Promise<ApiResponse<T>> {
    return this.toApiResponse(
      this.client.put<T>(url, this.buildPayloadOptions(data, options)),
    );
  }

  public patch<T>(
    url: string,
    data?: unknown,
    options?: ApiRequestOptions,
  ): Promise<ApiResponse<T>> {
    return this.toApiResponse(
      this.client.patch<T>(url, this.buildPayloadOptions(data, options)),
    );
  }

  public delete<T>(
    url: string,
    options?: ApiRequestOptions,
  ): Promise<ApiResponse<T>> {
    return this.toApiResponse(this.client.delete<T>(url, options));
  }
}

export const apiClient = new ApiClient();
