export async function initMocks(serviceWorkerUrl?: string): Promise<void> {
  if (typeof window === "undefined") {
    return;
  }

  if (process.env.NODE_ENV === "development") {
    const { startMocking } = await import("./browser");
    await startMocking(serviceWorkerUrl);
  }
}
