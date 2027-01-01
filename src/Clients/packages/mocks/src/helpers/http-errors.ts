import { HttpResponse } from "msw";

import { generateTraceId } from "@workspace/utils/trace";

/**
 * Creates an RFC 9110 Problem Details response for validation errors.
 * @param errors - Map of field names to validation error messages.
 * @param status - HTTP status code (defaults to `400`).
 * @returns An MSW JSON error response with `traceId`.
 * @see https://tools.ietf.org/html/rfc9110#section-15.5.1
 */
export function createValidationErrorResponse(
  errors: Record<string, string[]>,
  status = 400,
) {
  return HttpResponse.json(
    {
      type: "https://tools.ietf.org/html/rfc9110#section-15.5.1",
      title: "One or more validation errors occurred.",
      status,
      errors,
      traceId: generateTraceId(),
    },
    { status },
  );
}

/**
 * Shorthand 404 response with a plain-text body.
 * @param entity - Name of the missing entity included in the body.
 * @returns A `404 Not Found` MSW `HttpResponse`.
 */
export function createNotFoundResponse(entity: string) {
  return new HttpResponse(`${entity} not found`, { status: 404 });
}

/**
 * Creates an RFC 9110 Problem Details response for optimistic concurrency conflicts (`412 Precondition Failed`).
 * @param detail - Conflict message returned in `title`.
 * @returns A `412` MSW JSON error response with `traceId`.
 */
export function createPreconditionFailedResponse(
  detail = "The resource was modified by another request. Please retry with the latest version.",
) {
  return HttpResponse.json(
    {
      type: "https://tools.ietf.org/html/rfc9110#section-15.5.13",
      title: detail,
      status: 412,
      traceId: generateTraceId(),
    },
    { status: 412 },
  );
}

/**
 * Creates an RFC 9110 Problem Details response for domain/business errors (e.g., 404, 409, 422).
 * @param status - HTTP error status code.
 * @param title - Short error summary.
 * @param detail - Optional detailed error message.
 * @returns An MSW JSON error response with `traceId`.
 */
export function createProblemDetailsResponse(
  status: number,
  title: string,
  detail?: string,
) {
  return HttpResponse.json(
    {
      title,
      detail,
      status,
      traceId: generateTraceId(),
    },
    { status },
  );
}
