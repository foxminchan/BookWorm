import { expect } from "@playwright/test";

import { Given, Then, When } from "./fixtures";

Given("I am on my orders page", async ({ ordersPage }) => {
  await ordersPage.navigate();
});

Given("I have an order in my history", async ({ ordersPage }) => {
  await ordersPage.navigate();
  await ordersPage.assertNotEmpty();
});

Given("I am viewing an order detail page", async ({ ordersPage }) => {
  await ordersPage.navigate();
  await ordersPage.clickOrder(0);
});

Given("I am a new customer with no orders", async ({ page }) => {
  await page.addInitScript(() => {
    const origFetch = globalThis.fetch.bind(globalThis);
    globalThis.fetch = function (input: RequestInfo | URL, init?: RequestInit) {
      const url =
        typeof input === "string"
          ? input
          : input instanceof URL
            ? input.toString()
            : input.url;
      const method = (
        init?.method ?? (input instanceof Request ? input.method : "GET")
      ).toUpperCase();

      if (
        method === "GET" &&
        url.includes("/ordering/api/v1/orders") &&
        !/\/ordering\/api\/v1\/orders\/[^?]/.test(url)
      ) {
        const parsed = new URL(url, globalThis.location.origin);
        parsed.searchParams.set("pageIndex", "9999");
        const targetUrl = parsed.toString();
        const nextInput =
          input instanceof Request ? new Request(targetUrl, input) : targetUrl;
        return origFetch(nextInput, init);
      }

      return origFetch(input, init);
    };
  });
});

When("I navigate to my orders page", async ({ ordersPage }) => {
  await ordersPage.navigate();
});

Then("I should see a list of my orders", async ({ ordersPage }) => {
  await ordersPage.assertNotEmpty();
});

Then(
  "each order should display order ID, date, status, and total",
  async ({ ordersPage }) => {
    const count = await ordersPage.getOrdersCount();
    expect(count).toBeGreaterThan(0);

    const orderId = await ordersPage.getOrderId(0);
    const date = await ordersPage.getOrderDate(0);
    const status = await ordersPage.getOrderStatus(0);
    const total = await ordersPage.getOrderTotal(0);
    expect(orderId).toBeTruthy();
    expect(date).toBeTruthy();
    expect(status).toBeTruthy();
    expect(total).toBeGreaterThan(0);
  },
);

When("I click on an order from the list", async ({ ordersPage }) => {
  await ordersPage.clickOrder(0);
});

Then("I should see the complete order details", async ({ orderDetailPage }) => {
  await orderDetailPage.assertOrderVisible();
});

Then(
  "I should see all ordered items with quantities and prices",
  async ({ orderDetailPage }) => {
    const itemsCount = await orderDetailPage.getItemsCount();
    expect(itemsCount).toBeGreaterThan(0);

    const title = await orderDetailPage.getItemTitle(0);
    const quantity = await orderDetailPage.getItemQuantity(0);
    const price = await orderDetailPage.getItemPrice(0);
    expect(title).toBeTruthy();
    expect(quantity).toBeGreaterThan(0);
    expect(price).toBeGreaterThan(0);
  },
);

Then(
  "I should see subtotal, shipping, and total amounts",
  async ({ orderDetailPage }) => {
    const subtotal = await orderDetailPage.getSubtotal();
    const shippingText = await orderDetailPage.getShippingText();
    const total = await orderDetailPage.getTotal();
    expect(subtotal).toBeGreaterThan(0);
    expect(shippingText).toContain("Free");
    expect(total).toBeGreaterThan(0);
  },
);

When("I filter orders by {string}", async ({ ordersPage }, status: string) => {
  await ordersPage.filterByStatus(status);
});

Then("I should only see completed orders", async ({ ordersPage }) => {
  const count = await ordersPage.getOrdersCount();
  if (count > 0) {
    const statuses = await Promise.all(
      Array.from({ length: count }, (_, index) =>
        ordersPage.getOrderStatus(index),
      ),
    );
    for (const status of statuses) {
      expect(status.toLowerCase()).toContain("completed");
    }
  }
});

Then("I should return to my order history page", async ({ ordersPage }) => {
  await ordersPage.assertUrlContains("/account/orders");
  await expect(ordersPage.pageTitle).toBeVisible();
});
