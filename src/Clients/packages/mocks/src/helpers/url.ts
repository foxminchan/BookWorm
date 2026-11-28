/** Build a wildcard mock URL that matches both gateway and standalone dev origins. */
export function mockUrl(path: string): string {
  return `*${path}`;
}
