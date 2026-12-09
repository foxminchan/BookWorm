/**
 * Truncates text for meta descriptions.
 */
export function truncateDescription(text: string, maxLength = 160): string {
  if (text.length <= maxLength) return text;
  return text.substring(0, maxLength - 3).trim() + "...";
}

/**
 * Generates canonical URL for the current path.
 */
export function getCanonicalUrl(
  path: string,
  baseUrl = "https://bookworm.com",
): string {
  return `${baseUrl}${path}`;
}

/**
 * Generates rich image object with proper alt text for accessibility and SEO.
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
 * Builds query string from search params object, excluding empty values.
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
