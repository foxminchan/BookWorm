import { HttpResponse, type RequestHandler, http, passthrough } from "msw";

type E2ECopilotMockConfig = {
  status?: number;
};

function getE2ECopilotMock(): E2ECopilotMockConfig | undefined {
  return (globalThis as { __e2eCopilotMock?: E2ECopilotMockConfig })
    .__e2eCopilotMock;
}

const COPILOT_INFO_RESPONSE = {
  version: "2.0.0-rc.68",
  agents: {
    "chat-workflow": { name: "chat-workflow", className: "HttpAgent" },
  },
  audioFileTranscriptionEnabled: false,
  mode: "sse",
  threadEndpoints: {
    list: false,
    inspect: true,
    mutations: false,
    realtimeMetadata: false,
  },
  suggestions: true,
  openGenerativeUIEnabled: false,
  generativeUI: { enabled: true },
  telemetryDisabled: false,
};

function buildAgUiSseBody(message: string): string {
  const runId = `run-${Date.now()}`;
  const threadId = `thread-${Date.now()}`;
  const messageId = `msg-${Date.now()}`;
  const events = [
    { type: "RUN_STARTED", threadId, runId },
    { type: "TEXT_MESSAGE_START", messageId, role: "assistant" },
    { type: "TEXT_MESSAGE_CONTENT", messageId, delta: message },
    { type: "TEXT_MESSAGE_END", messageId },
    { type: "RUN_FINISHED", threadId, runId },
  ];
  return events.map((e) => `data: ${JSON.stringify(e)}\n\n`).join("");
}

export const copilotHandlers: RequestHandler[] = [
  http.get("/api/copilotkit/info", () => {
    if (!getE2ECopilotMock()) {
      return passthrough();
    }
    return HttpResponse.json(COPILOT_INFO_RESPONSE);
  }),

  http.post("/api/copilotkit", async ({ request }) => {
    const mock = getE2ECopilotMock();
    if (!mock) {
      return passthrough();
    }

    let body: { method?: string } | null = null;
    try {
      body = (await request.clone().json()) as { method?: string };
    } catch {
      body = null;
    }

    if (body?.method === "info") {
      return HttpResponse.json(COPILOT_INFO_RESPONSE);
    }

    if (mock.status === 503) {
      return HttpResponse.json(
        { error: "Service Unavailable" },
        { status: 503 },
      );
    }

    if (mock.status === 429) {
      return HttpResponse.json(
        { error: "Rate limit exceeded" },
        { status: 429 },
      );
    }

    return new HttpResponse(
      buildAgUiSseBody(
        "Here are some uplifting and relevant book recommendations for you, including The Great Gatsby, Atomic Habits, and The Design of Everyday Things!",
      ),
      {
        status: 200,
        headers: {
          "Content-Type": "text/event-stream",
          "Cache-Control": "no-cache",
          Connection: "keep-alive",
        },
      },
    );
  }),

  http.post("/api/copilotkit/*", () => {
    const mock = getE2ECopilotMock();
    if (!mock) {
      return passthrough();
    }

    if (mock.status === 503) {
      return HttpResponse.json(
        { error: "Service Unavailable" },
        { status: 503 },
      );
    }

    if (mock.status === 429) {
      return HttpResponse.json(
        { error: "Rate limit exceeded" },
        { status: 429 },
      );
    }

    return new HttpResponse(
      buildAgUiSseBody(
        "Here are some uplifting and relevant book recommendations for you, including The Great Gatsby, Atomic Habits, and The Design of Everyday Things!",
      ),
      {
        status: 200,
        headers: {
          "Content-Type": "text/event-stream",
          "Cache-Control": "no-cache",
          Connection: "keep-alive",
        },
      },
    );
  }),
];
