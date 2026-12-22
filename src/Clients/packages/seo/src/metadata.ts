import type { Metadata } from "next";

export type MetadataImage = {
  url: string;
  alt?: string;
  width?: number;
  height?: number;
};

export type MetadataGenerator = Omit<Metadata, "description" | "title"> & {
  title: string;
  titleTemplate?: string;
  description: string;
  appName?: string;
  baseUrl?: string;
  image?: string | MetadataImage;
  creatorName?: string;
  publisherName?: string;
  appendAppName?: boolean;
  noIndex?: boolean;
};

/**
 * Generates consistent Next.js page metadata with Open Graph and Twitter defaults.
 * @param options - Page title, description, image, indexing, and branding overrides.
 * @returns A Next.js `Metadata` object ready to export from a route or layout.
 */
export function createMetadata({
  title,
  titleTemplate,
  description,
  image,
  appName = "BookWorm",
  baseUrl,
  creatorName = "BookWorm",
  publisherName = "BookWorm",
  appendAppName = false,
  noIndex = false,
  openGraph,
  twitter,
  robots,
  generator = "Next.js",
  ...properties
}: MetadataGenerator): Metadata {
  const parsedTitle =
    appendAppName && !title.includes(appName) ? `${title} | ${appName}` : title;
  const socialTitle = title.includes(appName) ? title : `${title} | ${appName}`;
  const images = image
    ? [
        typeof image === "string"
          ? { url: image, width: 1200, height: 630, alt: title }
          : image,
      ]
    : undefined;

  let resolvedRobots = robots;
  if (!resolvedRobots && noIndex) {
    resolvedRobots = { index: false, follow: false };
  }

  return {
    title: titleTemplate
      ? { default: parsedTitle, template: titleTemplate }
      : parsedTitle,
    description,
    applicationName: appName,
    generator,
    ...(baseUrl ? { metadataBase: new URL(baseUrl) } : {}),
    creator: creatorName,
    publisher: publisherName,
    ...(resolvedRobots ? { robots: resolvedRobots } : {}),
    formatDetection: {
      email: false,
      address: false,
      telephone: false,
    },
    openGraph: {
      type: "website",
      title: socialTitle,
      description,
      siteName: appName,
      locale: "en_US",
      ...(images ? { images } : {}),
      ...openGraph,
    },
    twitter: {
      card: "summary_large_image",
      title: socialTitle,
      description,
      ...(images ? { images } : {}),
      ...twitter,
    },
    ...properties,
  };
}
