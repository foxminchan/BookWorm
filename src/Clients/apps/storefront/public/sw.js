const CACHE_NAME = "bookworm-static-v1";
const OFFLINE_URL = "/offline";
const PRECACHE_URLS = [
  OFFLINE_URL,
  "/web-app-manifest-192x192.png",
  "/favicon.ico",
];

const STATIC_ASSET_PATTERN = /\.(?:png|jpg|jpeg|svg|webp|ico|woff2)$/i;

function isImmutableAsset(pathname) {
  return (
    pathname.startsWith("/_next/static/") ||
    pathname.startsWith("/commerce-assets/_next/static/")
  );
}

function shouldSkip(pathname) {
  return (
    pathname.startsWith("/api/") ||
    pathname === "/sw.js" ||
    pathname === "/mockServiceWorker.js" ||
    pathname === "/manifest.webmanifest"
  );
}

function isCacheableResponse(response) {
  return response?.status === 200 && response.type === "basic";
}

async function cacheNetworkResponse(request, fallback) {
  try {
    const response = await fetch(request);
    if (isCacheableResponse(response)) {
      const cache = await caches.open(CACHE_NAME);
      await cache.put(request, response.clone());
    }
    return response;
  } catch {
    return fallback || Response.error();
  }
}

async function handleStaticAsset(event, request) {
  const cached = await caches.match(request);
  const networkFetch = cacheNetworkResponse(request, cached);
  if (cached) {
    event.waitUntil(networkFetch);
    return cached;
  }
  return networkFetch;
}

self.addEventListener("install", (event) => {
  event.waitUntil(
    caches
      .open(CACHE_NAME)
      .then((cache) => cache.addAll(PRECACHE_URLS))
      .then(() => self.skipWaiting()),
  );
});

self.addEventListener("activate", (event) => {
  event.waitUntil(
    caches
      .keys()
      .then((keys) =>
        Promise.all(
          keys
            .filter(
              (key) => key.startsWith("bookworm-static-") && key !== CACHE_NAME,
            )
            .map((key) => caches.delete(key)),
        ),
      )
      .then(() => self.clients.claim()),
  );
});

self.addEventListener("fetch", (event) => {
  const { request } = event;

  if (request.method !== "GET") {
    return;
  }

  const url = new URL(request.url);
  if (url.origin !== self.location.origin || shouldSkip(url.pathname)) {
    return;
  }

  if (request.mode === "navigate") {
    event.respondWith(
      fetch(request).catch(async () => {
        const cached = await caches.match(OFFLINE_URL);
        return (
          cached ||
          new Response("You are currently offline.", {
            status: 503,
            headers: { "Content-Type": "text/plain; charset=utf-8" },
          })
        );
      }),
    );
    return;
  }

  if (isImmutableAsset(url.pathname)) {
    event.respondWith(
      caches.match(request).then(async (cached) => {
        if (cached) {
          return cached;
        }
        const response = await fetch(request);
        if (isCacheableResponse(response)) {
          const cache = await caches.open(CACHE_NAME);
          await cache.put(request, response.clone());
        }
        return response;
      }),
    );
    return;
  }

  if (STATIC_ASSET_PATTERN.test(url.pathname)) {
    event.respondWith(handleStaticAsset(event, request));
  }
});
