import { HttpResponse } from "msw";

import { HttpHeaders } from "@workspace/api-client/headers";

const DEFAULT_ALLOW_HEADERS = [
  HttpHeaders.Authorization,
  HttpHeaders.CacheControl,
  HttpHeaders.ContentType,
  HttpHeaders.IfMatch,
  HttpHeaders.IfNoneMatch,
  HttpHeaders.RequestId,
].join(", ");

const DEFAULT_EXPOSE_HEADERS = [
  HttpHeaders.ETag,
  HttpHeaders.PaginationCount,
  HttpHeaders.Link,
  HttpHeaders.RetryAfter,
].join(", ");

/**
 * Builds CORS headers for MSW mock responses, echoing the request `Origin`
 * and `Access-Control-Request-Headers` when present.
 * @param request - The incoming mocked `Request`.
 * @param extraHeaders - Optional additional headers merged into the result.
 * @returns A header record containing the computed CORS headers.
 */
export function createCorsHeaders(
  request: Request,
  extraHeaders?: Record<string, string>,
): Record<string, string> {
  const origin = request.headers.get("Origin") || "*";
  const requestedHeaders = request.headers.get(
    "Access-Control-Request-Headers",
  );

  return {
    "Access-Control-Allow-Origin": origin,
    "Access-Control-Allow-Credentials": "true",
    "Access-Control-Allow-Methods":
      "GET, POST, PUT, PATCH, DELETE, OPTIONS, QUERY",
    "Access-Control-Allow-Headers": requestedHeaders || DEFAULT_ALLOW_HEADERS,
    "Access-Control-Expose-Headers": DEFAULT_EXPOSE_HEADERS,
    ...extraHeaders,
  };
}

/**
 * Returns a `204 No Content` CORS preflight response for MSW handlers.
 * @param request - The incoming `OPTIONS` preflight `Request`.
 * @returns An empty `204` `HttpResponse` populated with CORS headers.
 */
export function createPreflightResponse(request: Request) {
  return new HttpResponse(null, {
    status: 204,
    headers: createCorsHeaders(request),
  });
}

/**
 * Applies CORS headers derived from `request` onto an existing `Response` in place.
 * @param request - The incoming mocked `Request`.
 * @param response - The `Response` instance to mutate.
 * @returns The same `Response` instance with CORS headers attached.
 */
export function withCorsHeaders(
  request: Request,
  response: Response,
): Response {
  for (const [key, value] of Object.entries(createCorsHeaders(request))) {
    response.headers.set(key, value);
  }
  return response;
}
