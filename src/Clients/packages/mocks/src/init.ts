/**
 * Lazily starts the MSW browser worker in development browser environments.
 * @param serviceWorkerUrl - Optional custom URL for the MSW service worker script.
 */
export async function initMocks(serviceWorkerUrl?: string): Promise<void> {
  if (typeof window === "undefined") {
    return;
  }

  if (process.env.NODE_ENV === "development") {
    const { startMocking } = await import("./browser");
    await startMocking(serviceWorkerUrl);
  }
}
