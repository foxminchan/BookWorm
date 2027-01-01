/**
 * Builds a wildcard mock URL matching both gateway and standalone dev origins.
 * @param path - Endpoint path starting with `/`.
 * @returns Wildcard URL pattern prefixed with `*`.
 */
export function mockUrl(path: string): string {
  return `*${path}`;
}
