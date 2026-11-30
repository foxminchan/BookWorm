import type { Viewport } from "next";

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
