import ky, {
  isHTTPError,
  type KyInstance,
  type Options,
  type ResponsePromise,
  type SearchParamsOption,
} from "ky";

import apiConfig, { type ApiClientConfig } from "./config";
import { HttpHeaders } from "./headers";

export { HTTPError, isHTTPError } from "ky";
export { HttpHeaders } from "./headers";
export type { ApiClientConfig } from "./config";

const parsedMaxRetries = Number(process.env.NEXT_PUBLIC_MAX_RETRIES);
const DEFAULT_MAX_RETRIES =
  process.env.NEXT_PUBLIC_MAX_RETRIES !== undefined &&
  process.env.NEXT_PUBLIC_MAX_RETRIES !== "" &&
  Number.isFinite(parsedMaxRetries) &&
  parsedMaxRetries >= 0
    ? parsedMaxRetries
    : 2;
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

/**
 * Formats a finite numeric version as a strong HTTP ETag header value (e.g. `"3"`).
 * @param version - The numeric row version to quote.
 * @returns A quoted ETag string, or `undefined` when the version is missing or non-finite.
 */
export function formatETag(version?: number | null): string | undefined {
  if (version === undefined || version === null || !Number.isFinite(version)) {
    return undefined;
  }

  return `"${version}"`;
}

/**
 * Returns the trimmed value of a response header, or `undefined` if absent or blank.
 * @param headers - The HTTP headers collection to read from.
 * @param name - The case-insensitive header name.
 * @returns The trimmed header value, or `undefined` when missing or empty.
 */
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

/**
 * Determines whether an error is a Ky `HTTPError` with status `412 Precondition Failed`
 * (optimistic concurrency / ETag mismatch).
 * @param error - The caught error value to inspect.
 * @returns `true` if the error represents an HTTP 412 response; otherwise `false`.
 */
export function isPreconditionFailedError(error: unknown): boolean {
  return isHTTPError(error) && error.response.status === 412;
}

export type ProblemDetails = {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
};

function getStatusFallbackMessage(status: number): string | null {
  switch (status) {
    case 401:
      return "Your session has expired. Please sign in again.";
    case 403:
      return "You do not have permission to perform this action.";
    case 404:
      return "The requested resource was not found.";
    case 409:
      return "This request conflicts with the current state of the resource.";
    case 412:
      return "This resource was modified by someone else. Please refresh and try again.";
    case 422:
      return "The request could not be processed due to a validation or business rule error.";
    case 429:
      return "Too many requests. Please wait a moment and try again.";
    default:
      return status >= 500
        ? "A server error occurred. Please try again later."
        : null;
  }
}

/**
 * Parses an RFC 7807 ProblemDetails JSON body from a cloned `HTTPError` response.
 * @param error - The caught error value to inspect.
 * @returns The parsed {@link ProblemDetails} object, or `null` if unavailable or invalid JSON.
 */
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

/**
 * Extracts a user-facing error message from a ProblemDetails response
 * (`detail`, then `title`), falling back to `fallback` when unavailable.
 * @param error - The caught error value to inspect.
 * @param fallback - Default message returned when no ProblemDetails message exists.
 * @returns The extracted error message or `fallback`.
 */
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

  if (isHTTPError(error)) {
    const statusMessage = getStatusFallbackMessage(error.response.status);
    if (statusMessage) {
      return statusMessage;
    }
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

  /**
   * Sends a `GET` request and returns the parsed response body with status and headers.
   * @param url - Relative or absolute request URL.
   * @param options - Optional Ky request options and Next.js fetch cache metadata.
   * @returns The parsed {@link ApiResponse}.
   */
  public get<T>(
    url: string,
    options?: ApiRequestOptions,
  ): Promise<ApiResponse<T>> {
    return this.toApiResponse(this.client.get<T>(url, options));
  }

  /**
   * Sends a conditional `GET` with `Cache-Control: no-cache` and an optional `If-None-Match` header.
   * Treats HTTP `304 Not Modified` as a non-error result returning `{ data: null, etag, notModified: true }`.
   * @param url - Relative or absolute request URL.
   * @param options - Optional `ifNoneMatch` ETag, search params, abort signal, cache, and timeout settings.
   * @returns A {@link ConditionalResponse} indicating whether the resource was modified.
   */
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

  /**
   * Sends an HTTP `QUERY` request with an optional JSON or `FormData` payload.
   * @param url - Relative or absolute request URL.
   * @param data - Optional request body (`FormData` sent raw; other values serialized as JSON).
   * @param options - Optional Ky request options and Next.js fetch cache metadata.
   * @returns The parsed {@link ApiResponse}.
   */
  public query<T>(
    url: string,
    data?: unknown,
    options?: ApiRequestOptions,
  ): Promise<ApiResponse<T>> {
    return this.toApiResponse(
      this.client.query<T>(url, this.buildPayloadOptions(data, options)),
    );
  }

  /**
   * Sends a `POST` request with an optional JSON or `FormData` payload.
   * Retries are enabled for `POST` only when the `X-Request-Id` idempotency header is supplied.
   * @param url - Relative or absolute request URL.
   * @param data - Optional request body (`FormData` sent raw; other values serialized as JSON).
   * @param options - Optional Ky request options, headers, and Next.js fetch cache metadata.
   * @returns The parsed {@link ApiResponse}.
   */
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

  /**
   * Sends a `PUT` request with an optional JSON or `FormData` payload.
   * @param url - Relative or absolute request URL.
   * @param data - Optional request body (`FormData` sent raw; other values serialized as JSON).
   * @param options - Optional Ky request options and Next.js fetch cache metadata.
   * @returns The parsed {@link ApiResponse}.
   */
  public put<T>(
    url: string,
    data?: unknown,
    options?: ApiRequestOptions,
  ): Promise<ApiResponse<T>> {
    return this.toApiResponse(
      this.client.put<T>(url, this.buildPayloadOptions(data, options)),
    );
  }
}

export const apiClient = new ApiClient();
