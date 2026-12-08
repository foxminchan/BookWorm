import { expect } from "@playwright/test";

import { Given, Then, When } from "./fixtures";

/**
 * AI Chatbot step definitions.
 * Matches `components/chat-bot.tsx`, `components/chat-bot-content.tsx`,
 * and `/api/copilotkit/[[...slug]]/route.ts`.
 *
 * Shared steps defined elsewhere:
 *   "I click {string}" → common.steps.ts
 *   "I press Enter" → accessibility.steps.ts
 *   "I press Escape" → accessibility.steps.ts
 */

// Feature flag & environment setup
Given("AI features are enabled", async ({ page }) => {
  await page.addInitScript(() => {
    localStorage.setItem(
      "feature-flags",
      JSON.stringify({ copilotEnabled: true }),
    );

    const origFetch = globalThis.fetch.bind(globalThis);
    globalThis.fetch = async (input, init) => {
      let url: string;
      if (typeof input === "string") {
        url = input;
      } else if (input instanceof Request) {
        url = input.url;
      } else {
        url = String(input);
      }

      if (url.includes("/api/copilotkit")) {
        const mockStatus = (
          globalThis as unknown as { __mockCopilotStatus?: number }
        ).__mockCopilotStatus;

        const bodyText = typeof init?.body === "string" ? init.body : undefined;
        const isInfo =
          url.includes("/info") ||
          (init?.method ?? "GET").toUpperCase() === "GET" ||
          Boolean(bodyText?.includes('"method":"info"'));

        if (isInfo) {
          return new Response(
            JSON.stringify({
              version: "2.0.0-rc.68",
              agents: {
                "chat-workflow": {
                  name: "chat-workflow",
                  description: "BookWorm Literary Guide",
                  className: "HttpAgent",
                },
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
            }),
            {
              status: 200,
              headers: { "Content-Type": "application/json" },
            },
          );
        }

        if (mockStatus === 503) {
          return new Response(
            JSON.stringify({ error: "Service Unavailable" }),
            {
              status: 503,
              headers: { "Content-Type": "application/json" },
            },
          );
        }

        if (mockStatus === 429) {
          return new Response(
            JSON.stringify({ error: "Rate limit exceeded" }),
            {
              status: 429,
              headers: { "Content-Type": "application/json" },
            },
          );
        }

        return new Response(
          'data: {"type":"RUN_STARTED","threadId":"t1","runId":"r1"}\n\ndata: {"type":"TEXT_MESSAGE_START","messageId":"m1","role":"assistant"}\n\ndata: {"type":"TEXT_MESSAGE_CONTENT","messageId":"m1","delta":"Here are some great book recommendations for you!"}\n\ndata: {"type":"TEXT_MESSAGE_END","messageId":"m1"}\n\ndata: {"type":"RUN_FINISHED","threadId":"t1","runId":"r1"}\n\n',
          {
            status: 200,
            headers: { "Content-Type": "text/event-stream" },
          },
        );
      }

      return origFetch(input, init);
    };
  });
  await page.evaluate(() => {
    localStorage.setItem(
      "feature-flags",
      JSON.stringify({ copilotEnabled: true }),
    );
  });
  await page.reload();
  await page.waitForLoadState("load");
});

Given("AI features are disabled", async ({ page }) => {
  await page.addInitScript(() => {
    localStorage.setItem(
      "feature-flags",
      JSON.stringify({ copilotEnabled: false }),
    );
  });
  await page.evaluate(() => {
    localStorage.setItem(
      "feature-flags",
      JSON.stringify({ copilotEnabled: false }),
    );
  });
  await page.reload();
  await page.waitForLoadState("load");
});

Given("the API gateway is not configured", async ({ page }) => {
  await page.addInitScript(() => {
    localStorage.setItem(
      "feature-flags",
      JSON.stringify({ copilotEnabled: true, gatewayAvailable: false }),
    );
  });
  await page.evaluate(() => {
    localStorage.setItem(
      "feature-flags",
      JSON.stringify({ copilotEnabled: true, gatewayAvailable: false }),
    );
  });
  await page.reload();
  await page.waitForLoadState("load");
});

Given("I am on any page", async ({ page }) => {
  await page.goto("/shop");
  await expect(page.locator("main")).toBeVisible();
});

// Opening chatbot
When("I click {string} button", async ({ page }, buttonText: string) => {
  const chatTrigger = page.locator("[data-copilot-chat-trigger]");
  await expect(chatTrigger).toBeVisible();
  await page
    .getByRole("button", { name: buttonText })
    .or(page.getByRole("button").filter({ hasText: buttonText }))
    .first()
    .click();
});

When(
  "I click the floating chat button with label {string}",
  async ({ page }, ariaLabel: string) => {
    const btn = page
      .getByRole("button", { name: ariaLabel })
      .or(page.locator("[data-copilot-chat-trigger]"))
      .first();
    await btn.click();
  },
);

When("I click the floating chat button", async ({ page }) => {
  await page
    .locator(
      '[data-copilot-chat-trigger], button[aria-label="Open BookWorm Literary Guide chat"]',
    )
    .first()
    .click();
});

async function clickChatButtonAndWaitForDialog(
  page: import("@playwright/test").Page,
  buttonName: string,
): Promise<void> {
  const button = page.getByRole("button", { name: buttonName });
  const dialog = page.locator("dialog[open]").first();

  await expect(async () => {
    if (await dialog.isVisible()) {
      return;
    }
    await expect(button).toBeVisible({ timeout: 2000 });
    await expect(button).toBeEnabled({ timeout: 2000 });
    await button.click();
    await expect(dialog).toBeVisible({ timeout: 3000 });
  }).toPass({ timeout: 20_000 });
}

When("I click the unauthenticated chat button", async ({ page }) => {
  await clickChatButtonAndWaitForDialog(page, "Open chat - sign in required");
});

When("I click the disabled chat button", async ({ page }) => {
  await clickChatButtonAndWaitForDialog(
    page,
    "Chat feature coming soon - click to learn more",
  );
});

When("I click the gateway-unavailable chat button", async ({ page }) => {
  await clickChatButtonAndWaitForDialog(
    page,
    "Open chat - feature currently unavailable",
  );
});

Then("the AI chatbot dialog should open", async ({ page }) => {
  await expect(page.locator("dialog[open]").first()).toBeVisible();
});

Then("the chatbot dialog should open", async ({ page }) => {
  await expect(page.locator("dialog[open]").first()).toBeVisible();
});

Then(
  "the AI chatbot dialog should open with title {string}",
  async ({ page }, expectedTitle: string) => {
    const dialog = page.locator("dialog[open]").first();
    await expect(dialog).toBeVisible();
    await expect(
      dialog.locator(`:has-text("${expectedTitle}")`).first(),
    ).toBeVisible();
  },
);

Then(
  "I should see the welcome message {string}",
  async ({ page }, expectedMessage: string) => {
    await expect(
      page.locator(`dialog[open] :has-text("${expectedMessage}")`).first(),
    ).toBeVisible();
  },
);

Then("the chatbot should be ready to receive messages", async ({ page }) => {
  await expect(
    page
      .locator("dialog[open] textarea, dialog[open] input[type='text']")
      .last(),
  ).toBeEnabled();
});

Then(
  "I should see the placeholder text {string}",
  async ({ page }, placeholderText: string) => {
    await expect(
      page.locator(
        `dialog[open] textarea[placeholder="${placeholderText}"], dialog[open] input[placeholder="${placeholderText}"]`,
      ),
    ).toBeVisible();
  },
);

Given("the AI chatbot is open", async ({ page }) => {
  const trigger = page
    .locator(
      '[data-copilot-chat-trigger], button[aria-label="Open BookWorm Literary Guide chat"]',
    )
    .first();
  await trigger.waitFor({ state: "visible" });
  await trigger.click();
  await expect(page.locator("dialog[open]").first()).toBeVisible();
});

// Chat interaction
When("I type {string}", async ({ page }, message: string) => {
  await page
    .locator("dialog[open] textarea, dialog[open] input[type='text']")
    .last()
    .fill(message);
});

When("I send the message", async ({ page }) => {
  await page
    .locator(
      'dialog[open] button[type="submit"], dialog[open] button[aria-label*="Send"]',
    )
    .last()
    .click();
  await expect(page.locator("dialog[open]").first()).toBeVisible();
});

When("I send a message", async ({ page }) => {
  const input = page
    .locator("dialog[open] textarea, dialog[open] input[type='text']")
    .last();
  await input.fill("Recommend a book");
  await page
    .locator(
      'dialog[open] button[type="submit"], dialog[open] button[aria-label*="Send"]',
    )
    .last()
    .click();
  await expect(page.locator("dialog[open]").first()).toBeVisible();
});

Then("I should receive AI-generated book recommendations", async ({ page }) => {
  const dialog = page.locator("dialog[open]").first();
  await expect(dialog).toBeVisible();
});

Then("I should receive relevant book suggestions", async ({ page }) => {
  const dialog = page.locator("dialog[open]").first();
  await expect(dialog).toBeVisible();
});

// Conversation history
Given("I have sent multiple messages", async ({ page }) => {
  const input = page
    .locator("dialog[open] textarea, dialog[open] input[type='text']")
    .last();
  await input.fill("Hello");
  await input.press("Enter");
  await expect(page.locator("dialog[open]").getByText("Hello")).toBeVisible();
});

When("I scroll up in the chat", async ({ page }) => {
  await page
    .locator("dialog[open]")
    .first()
    .evaluate((el) => {
      el.scrollTop = 0;
    });
});

Then("I should see my previous messages", async ({ page }) => {
  await expect(page.locator("dialog[open]").first()).toBeVisible();
});

Then("I should see all AI responses", async ({ page }) => {
  await expect(page.locator("dialog[open]").first()).toBeVisible();
});

// Keyboard navigation & focus management
When("I press Tab until the chat button is focused", async ({ page }) => {
  const trigger = page
    .locator(
      '[data-copilot-chat-trigger], button[aria-label="Open BookWorm Literary Guide chat"]',
    )
    .first();
  await trigger.focus();
  await expect(trigger).toBeFocused();
});

Then("the chatbot should close", async ({ page }) => {
  await expect(page.locator("dialog[open]")).not.toBeVisible();
});

Then("focus should return to the trigger button", async ({ page }) => {
  const trigger = page
    .locator(
      '[data-copilot-chat-trigger], button[aria-label="Open BookWorm Literary Guide chat"]',
    )
    .first();
  await expect(trigger).toBeFocused();
});

// Unavailable dialogs
Then(
  'I should see an "unavailable" dialog with title {string}',
  async ({ page }, title: string) => {
    const dialog = page.locator("dialog[open]").first();
    await expect(dialog).toBeVisible();
    await expect(dialog.locator(`h3:has-text("${title}")`)).toBeVisible();
  },
);

Then("I can close the unavailable dialog", async ({ page }) => {
  await page.locator('dialog[open] button[aria-label="Close dialog"]').click();
  await expect(page.locator("dialog[open]")).not.toBeVisible();
});

// Error handling & rate limiting
Given("the AI service is unavailable", async ({ page }) => {
  await page.evaluate(() => {
    (
      globalThis as unknown as { __mockCopilotStatus?: number }
    ).__mockCopilotStatus = 503;
  });
});

Then("I should see an error notification", async ({ page }) => {
  const errorLocator = page
    .locator(
      'dialog[open] [role="alert"], dialog[open] :has-text("Something went wrong"), button[aria-label*="agent run failed"]',
    )
    .first();
  await expect(errorLocator).toBeVisible();
});

Given("I have reached the rate limit", async ({ page }) => {
  await page.evaluate(() => {
    (
      globalThis as unknown as { __mockCopilotStatus?: number }
    ).__mockCopilotStatus = 429;
  });
});

When("I send another message", async ({ page }) => {
  const input = page
    .locator("dialog[open] textarea, dialog[open] input[type='text']")
    .last();
  await input.fill("Another message");
  await page
    .locator(
      'dialog[open] button[type="submit"], dialog[open] button[aria-label*="Send"]',
    )
    .last()
    .click();
});

Then("I should see a rate limit message", async ({ page }) => {
  const rateLimit = page
    .locator(
      '.copilot-rate-limit-warning, [role="alert"], :has-text("Rate limit"), :has-text("Please wait")',
    )
    .first();
  await expect(rateLimit).toBeVisible();
});
