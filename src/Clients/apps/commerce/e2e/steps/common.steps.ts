import { expect } from "@playwright/test";

import { Given, Then, When } from "./fixtures";

const MOCK_USER = {
  id: "test-user-id",
  name: "Test User",
  email: "test@example.com",
  emailVerified: true,
  createdAt: new Date().toISOString(),
  updatedAt: new Date().toISOString(),
};

const MOCK_SESSION = {
  id: "test-session-id",
  userId: MOCK_USER.id,
  token: "mock-session-token",
  expiresAt: new Date(Date.now() + 86400 * 1000).toISOString(),
  createdAt: new Date().toISOString(),
  updatedAt: new Date().toISOString(),
};

async function setupAuthenticatedSession(
  page: import("@playwright/test").Page,
): Promise<void> {
  let isSignedIn = true;

  await page.context().addCookies([
    {
      name: "better-auth.session_token",
      value: "mock-session-token",
      domain: "localhost",
      path: "/",
    },
  ]);

  await page.route("**/api/auth/get-session*", async (route) => {
    if (!isSignedIn) {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify(null),
      });
      return;
    }

    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        user: MOCK_USER,
        session: MOCK_SESSION,
      }),
    });
  });

  await page.route("**/api/auth/sign-out*", async (route) => {
    isSignedIn = false;
    await page.context().clearCookies();
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      headers: {
        "Set-Cookie":
          "better-auth.session_token=; Path=/; Expires=Thu, 01 Jan 1970 00:00:00 GMT",
      },
      body: JSON.stringify({ success: true }),
    });
  });

  page.on("request", (req) => {
    if (req.url().includes("/api/auth/sign-out")) {
      isSignedIn = false;
      void page.context().clearCookies();
    }
  });
}

Given("the commerce application is running", async ({ request }) => {
  const response = await request.get("/basket", { maxRedirects: 0 });
  expect(response.status()).toBeLessThan(500);
});

Given("I am logged in as a customer", async ({ page }) => {
  await setupAuthenticatedSession(page);
});

Given("I am not logged in", async ({ page }) => {
  await page.context().clearCookies();
});

When("I visit {string}", async ({ page }, route: string) => {
  await page.goto(route);
});

When("I navigate to {string}", async ({ page }, route: string) => {
  await page.goto(route);
  await page.waitForLoadState("load");
});

Then(
  "I should be redirected to login with callbackUrl {string}",
  async ({ page }, route: string) => {
    const encodedRoute = encodeURIComponent(route);
    await expect(page).toHaveURL(
      new RegExp(String.raw`/login\?callbackUrl=${encodedRoute}`),
    );
  },
);

When("I click {string}", async ({ page }, buttonText: string) => {
  const button = page
    .locator(`button:has-text("${buttonText}"), a:has-text("${buttonText}")`)
    .first();
  await button.click();
  await page.waitForTimeout(300);
});

Then("I should see {string} message", async ({ page }, message: string) => {
  const element = page.locator(`:has-text("${message}")`).first();
  await expect(element).toBeVisible();
});

Then("I should see {string} link", async ({ page }, linkText: string) => {
  const link = page.locator(`a:has-text("${linkText}")`).first();
  await expect(link).toBeVisible();
});

Then("I should be logged out", async ({ page }) => {
  await expect
    .poll(async () => {
      const cookies = await page.context().cookies();
      return cookies.find((c) => c.name === "better-auth.session_token");
    })
    .toBeUndefined();
});

Then("I should be redirected to homepage", async ({ page }) => {
  await expect(page).toHaveURL(/\/$/);
});
