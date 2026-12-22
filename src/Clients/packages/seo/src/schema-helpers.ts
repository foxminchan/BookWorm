/**
 * Truncates text for meta descriptions, appending `"..."` when exceeding `maxLength`.
 * @param text - The raw description text.
 * @param maxLength - Maximum length of the resulting string (defaults to `160`).
 * @returns The original or truncated description string.
 */
export function truncateDescription(text: string, maxLength = 160): string {
  if (text.length <= maxLength) return text;
  return text.substring(0, maxLength - 3).trim() + "...";
}

/**
 * Generates a canonical URL by prepending `baseUrl` to `path`.
 * @param path - Route path beginning with `/`.
 * @param baseUrl - Origin URL prefix (defaults to `"https://bookworm.com"`).
 * @returns The full canonical URL string.
 */
export function getCanonicalUrl(
  path: string,
  baseUrl = "https://bookworm.com",
): string {
  return `${baseUrl}${path}`;
}

/**
 * Generates a rich image object with descriptive alt text for accessibility and SEO.
 * @param imageUrl - Image URL, or `null`/`undefined` when absent.
 * @param itemName - Display name of the book or item.
 * @param authors - Optional author list appended to the generated alt text.
 * @returns An image descriptor object, or `undefined` when `imageUrl` is empty.
 */
export function generateImageObject(
  imageUrl: string | null | undefined,
  itemName: string,
  authors?: Array<{ name: string | null }>,
): { url: string; alt: string; width: number; height: number } | undefined {
  if (!imageUrl) return undefined;

  const authorNames = authors
    ?.map((a) => a.name)
    .filter((name): name is string => Boolean(name));

  const alt =
    authorNames && authorNames.length > 0
      ? `${itemName} by ${authorNames.join(", ")} book cover`
      : `${itemName} book cover`;

  return {
    url: imageUrl,
    alt,
    width: 800,
    height: 1200,
  };
}

/**
 * Builds a URL query string from a params record, omitting empty values and `page=1`.
 * @param params - Key-value search parameter map.
 * @returns The serialized query string without a leading `?`.
 */
export function buildQueryString(
  params: Record<string, string | undefined>,
): string {
  const searchParams = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value && value !== "1" && key !== "page") {
      searchParams.set(key, value);
    }
    if (key === "page" && value && value !== "1") {
      searchParams.set(key, value);
    }
  });
  return searchParams.toString();
}
