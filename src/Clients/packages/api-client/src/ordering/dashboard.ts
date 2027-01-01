import type { Dashboard } from "@workspace/types/ordering/dashboard";

import { apiClient, HttpHeaders } from "../client";
import apiConfig from "../config";
import { API_ENDPOINTS } from "../endpoints";

/**
 * Consumes complete SSE frames from a dashboard stream, including frames split
 * across network chunks.
 * @param body - Response byte stream emitting `text/event-stream` frames.
 * @param onSnapshot - Callback invoked with each parsed {@link Dashboard} snapshot.
 * @param signal - Optional `AbortSignal` to cancel reading the stream.
 */
export async function readDashboardStream(
  body: ReadableStream<Uint8Array>,
  onSnapshot: (snapshot: Dashboard) => void,
  signal?: AbortSignal,
): Promise<void> {
  const reader = body.getReader();
  const abort = () => {
    void reader.cancel().catch(() => undefined);
  };
  signal?.addEventListener("abort", abort, { once: true });
  if (signal?.aborted) abort();
  const decoder = new TextDecoder();
  let buffer = "";
  try {
    for (;;) {
      const { done, value } = await reader.read();
      if (done) return;
      buffer += decoder.decode(value, { stream: true });
      let separator = /\r?\n\r?\n/.exec(buffer);
      while (separator?.index !== undefined) {
        const frame = buffer.slice(0, separator.index);
        buffer = buffer.slice(separator.index + separator[0].length);
        const lines = frame.split(/\r?\n/);
        const event = lines
          .find((line) => line.startsWith("event:"))
          ?.slice(6)
          .trim();
        const data = lines
          .filter((line) => line.startsWith("data:"))
          .map((line) => line.slice(5).replace(/^ /, ""))
          .join("\n");
        if (data && (!event || event === "dashboard")) {
          onSnapshot(JSON.parse(data) as Dashboard);
        }
        separator = /\r?\n\r?\n/.exec(buffer);
      }
    }
  } finally {
    signal?.removeEventListener("abort", abort);
    await reader.cancel().catch(() => undefined);
    reader.releaseLock();
  }
}

class DashboardStreamError extends Error {
  readonly status?: number;
  readonly contentType?: string | null;

  constructor(
    message: string,
    options?: { status?: number; contentType?: string | null },
  ) {
    super(message);
    this.name = "DashboardStreamError";
    this.status = options?.status;
    this.contentType = options?.contentType;
  }
}

async function getDashboardStreamBody(
  response: Response,
): Promise<ReadableStream<Uint8Array>> {
  const contentType = response.headers.get(HttpHeaders.ContentType);
  if (!response.ok || !response.body) {
    await response.body?.cancel();
    throw new DashboardStreamError(
      `Dashboard stream unavailable (status ${response.status})`,
      { status: response.status, contentType },
    );
  }
  if (!contentType?.includes("text/event-stream")) {
    await response.body.cancel();
    throw new DashboardStreamError(
      `Invalid dashboard stream response (content-type: ${contentType ?? "none"})`,
      { status: response.status, contentType },
    );
  }
  return response.body;
}

function waitForRetry(delay: number, signal: AbortSignal): Promise<void> {
  return new Promise((resolve) => {
    if (signal.aborted) return resolve();
    const finish = () => {
      clearTimeout(timer);
      signal.removeEventListener("abort", finish);
      resolve();
    };
    const timer = setTimeout(finish, delay);
    signal.addEventListener("abort", finish, { once: true });
  });
}

const dashboardApiClient = {
  async get(signal?: AbortSignal): Promise<Dashboard> {
    const response = await apiClient.get<Dashboard>(
      API_ENDPOINTS.ordering.dashboard.root,
      { signal },
    );
    return response.data;
  },

  subscribe(
    onSnapshot: (snapshot: Dashboard) => void,
    onDisconnect: () => void,
  ): () => void {
    const controller = new AbortController();
    const { signal } = controller;
    let delay = 1_000;
    const connect = async (): Promise<void> => {
      if (signal.aborted) return;
      try {
        const token = await apiClient.getAccessToken();
        if (signal.aborted) return;
        const response = await fetch(
          new URL(API_ENDPOINTS.ordering.dashboard.stream, apiConfig.baseUrl),
          {
            headers: {
              [HttpHeaders.Accept]: "text/event-stream",
              ...(token
                ? { [HttpHeaders.Authorization]: `Bearer ${token}` }
                : {}),
            },
            credentials: "include",
            cache: "no-store",
            signal,
          },
        );
        const body = await getDashboardStreamBody(response);
        await readDashboardStream(
          body,
          (snapshot) => {
            delay = 1_000;
            if (!signal.aborted) onSnapshot(snapshot);
          },
          signal,
        );
      } catch (error) {
        if (signal.aborted) return;
        const status =
          error instanceof DashboardStreamError ? error.status : undefined;
        console.warn("Dashboard SSE stream error:", {
          status,
          retryDelayMs: delay,
          errorMessage: error instanceof Error ? error.message : String(error),
        });
        if (status === 401 || status === 403) {
          onDisconnect();
          return;
        }
      }
      if (signal.aborted) return;
      onDisconnect();
      return waitForRetry(delay, signal).then(() => {
        delay = Math.min(delay * 2, 30_000);
        return connect();
      });
    };
    void connect();
    return () => controller.abort();
  },
};

export default dashboardApiClient;
