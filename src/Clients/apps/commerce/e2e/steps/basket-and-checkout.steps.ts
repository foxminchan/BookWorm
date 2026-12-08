import { expect } from "@playwright/test";

import { Given, Then, When } from "./fixtures";

Given("I am on the basket page", async ({ basketPage }) => {
  await basketPage.navigate();
});

Given(
  "I note the current basket item count",
  async ({ basketPage, scenarioData }) => {
    scenarioData.previousItemCount = await basketPage.getItemCount();
  },
);

Then(
  "I should see at least {int} item in the basket",
  async ({ basketPage }, minCount: number) => {
    const count = await basketPage.getItemCount();
    expect(count).toBeGreaterThanOrEqual(minCount);
  },
);

When(
  "I set quantity of item {int} to {int}",
  async ({ basketPage }, itemIndex: number, quantity: number) => {
    await basketPage.setItemQuantity(itemIndex - 1, quantity);
  },
);

Then("the subtotal should be calculated correctly", async ({ basketPage }) => {
  const subtotal = await basketPage.getSubtotal();
  expect(subtotal).toBeGreaterThan(0);
});

Then(
  "the shipping should be {string}",
  async ({ basketPage }, expectedShipping: string) => {
    const shippingText = await basketPage.shippingAmount.textContent();
    expect(shippingText).toContain(expectedShipping);
  },
);

Then("the total should be recalculated", async ({ basketPage }) => {
  await basketPage.assertTotalCalculated();
});

Then("I should see a removal confirmation dialog", async ({ basketPage }) => {
  await basketPage.assertRemoveDialogVisible();
});

When("I cancel the removal", async ({ basketPage }) => {
  await basketPage.cancelRemoveButton.click();
});

When("I confirm the removal", async ({ basketPage }) => {
  await basketPage.confirmRemoveButton.click();
  await expect(basketPage.removeItemDialog).toBeHidden();
});

Then("the item should remain in the basket", async ({ basketPage }) => {
  await expect(basketPage.removeItemDialog).toBeHidden();
  const count = await basketPage.getItemCount();
  expect(count).toBeGreaterThan(0);
});

Then(
  "the basket item count should decrease by {int}",
  async ({ basketPage, scenarioData }, decrement: number) => {
    const previousItemCount = Number(scenarioData.previousItemCount ?? 0);
    await expect(basketPage.basketItems).toHaveCount(
      previousItemCount - decrement,
    );
  },
);

When("I clear the basket", async ({ basketPage }) => {
  await basketPage.clearBasket();
});

Then("my basket should be empty", async ({ basketPage }) => {
  await basketPage.assertEmpty();
});

Then("there should be no checkout button visible", async ({ basketPage }) => {
  await expect(basketPage.checkoutButton).not.toBeVisible();
});

Then(
  "I should be redirected to the confirmation page",
  async ({ checkoutConfirmationPage }) => {
    await checkoutConfirmationPage.assertUrlContains("/checkout/confirmation");
  },
);

Then(
  "I should see a success message with order ID",
  async ({ checkoutConfirmationPage }) => {
    await checkoutConfirmationPage.assertConfirmationVisible();
    await checkoutConfirmationPage.assertOrderCreated();
  },
);

Then("I should see the order total", async ({ checkoutConfirmationPage }) => {
  const total = await checkoutConfirmationPage.getTotalAmount();
  expect(total).toMatch(/\$[\d,]+\.?\d*/);
});
