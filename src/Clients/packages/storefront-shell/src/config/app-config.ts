import type { Metadata, Viewport } from "next";

export const DEFAULT_SHIPPING_COST = 5;
export const ORDERS_PER_PAGE = 5;

export const APP_CONFIG = {
  name: "BookWorm",
  defaultUrl: "https://bookworm.com",
  defaultLocalUrl: "http://localhost:3000",
  email: {
    support: "support@bookworm.com",
  },
  social: {
    twitter: "https://twitter.com/bookworm",
    facebook: "https://facebook.com/bookworm",
  },
} as const;

export const STOREFRONT_VIEWPORT: Viewport = {
  width: "device-width",
  initialScale: 1,
  maximumScale: 5,
  userScalable: true,
  viewportFit: "cover",
  themeColor: [
    { media: "(prefers-color-scheme: light)", color: "#fbf8f1" },
    { media: "(prefers-color-scheme: dark)", color: "#1a1a1a" },
  ],
};

export const STOREFRONT_ICONS: NonNullable<Metadata["icons"]> = {
  icon: [
    {
      url: "/favicon-96x96.png",
      sizes: "96x96",
      type: "image/png",
    },
    {
      url: "/favicon.ico",
      sizes: "any",
    },
  ],
  apple: "/apple-touch-icon.png",
};

export const STOREFRONT_APPLE_WEB_APP: NonNullable<Metadata["appleWebApp"]> = {
  capable: true,
  statusBarStyle: "black-translucent",
  title: APP_CONFIG.name,
};
