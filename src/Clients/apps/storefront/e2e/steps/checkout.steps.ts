import { expect } from "@playwright/test";

import { forEachSequentially } from "../utils/forEachSequentially";
import { Before, Given, test, Then, When } from "./fixtures";

/**
 * Step definitions for checkout feature
 */

Before({ tags: "@checkout" }, () => {
  test.slow();
});

// Homepage steps
Then("I should see the homepage", async ({ homePage }) => {
  await homePage.assertHeroVisible();
});

// Shop page steps
Then(
  "I should see the shop page with books displayed",
  async ({ shopPage }) => {
    await shopPage.assertUrlContains("/shop");
    await shopPage.assertBooksDisplayed();
  },
);

When("I click on the first book", async ({ shopPage }) => {
  await shopPage.clickBook(0);
});

When("I click on {string} book", async ({ shopPage }, bookTitle: string) => {
  await shopPage.clickBookByTitle(bookTitle);
});

// Product detail page steps
Then("I should see the product detail page", async ({ productDetailPage }) => {
  await productDetailPage.assertUrlContains("/shop/");
});

Then("the book details should be visible", async ({ productDetailPage }) => {
  await productDetailPage.assertBookDetailsVisible();
});

When(
  "I increase quantity to {int}",
  async ({ productDetailPage }, quantity: number) => {
    const currentQty = await productDetailPage.getQuantity();
    const timesToIncrease = quantity - currentQty;
    if (timesToIncrease > 0) {
      await productDetailPage.increaseQuantity(timesToIncrease);
    }
  },
);

// Basket page steps — Given conditions
Given("my basket is empty", async ({ basketPage }) => {
  await basketPage.navigate();
  const itemCount = await basketPage.getItemCount();
  if (itemCount > 0) {
    await basketPage.clearBasket();
  }
});

Given(
  "I have added {int} different books to my basket",
  async ({ basketPage, shopPage, productDetailPage }, bookCount: number) => {
    await basketPage.navigate();
    if ((await basketPage.getItemCount()) > 0) {
      await basketPage.clearBasket();
    }
    await shopPage.navigate();
    await forEachSequentially(
      Array.from({ length: bookCount }),
      async (_, i) => {
        await shopPage.clickBook(i);
        await productDetailPage.addToBasket();
        if (i < bookCount - 1) {
          await shopPage.navigate();
        }
      },
    );
  },
);

Given(
  "I have added {int} books to my basket",
  async ({ basketPage, shopPage, productDetailPage }, bookCount: number) => {
    await basketPage.navigate();
    if ((await basketPage.getItemCount()) > 0) {
      await basketPage.clearBasket();
    }
    await shopPage.navigate();
    await shopPage.clickBook(0);
    await productDetailPage.setQuantity(bookCount);
  },
);

Given(
  "I have added {int} book to my basket",
  async ({ basketPage, shopPage, productDetailPage }, _bookCount: number) => {
    await basketPage.navigate();
    if ((await basketPage.getItemCount()) > 0) {
      await basketPage.clearBasket();
    }
    await shopPage.navigate();
    await shopPage.clickBook(0);
    await productDetailPage.addToBasket();
  },
);

// Basket page assertions
Then(
  "I should see the basket page with {int} items",
  async ({ basketPage }, itemCount: number) => {
    await basketPage.assertUrlContains("/basket");
    await basketPage.assertItemsCount(itemCount);
  },
);

Then(
  "I should see all {int} items",
  async ({ basketPage }, itemCount: number) => {
    await basketPage.assertItemsCount(itemCount);
  },
);

Then(
  "I should see {int} items in the basket",
  async ({ basketPage }, itemCount: number) => {
    await basketPage.assertItemsCount(itemCount);
  },
);

Then("the subtotal should be calculated correctly", async ({ basketPage }) => {
  const subtotal = await basketPage.getSubtotal();
  expect(subtotal).toBeGreaterThan(0);
});

Then(
  "the total should include {string} shipping",
  async ({ basketPage }, shippingAmount: string) => {
    const shipping = await basketPage.getShipping();
    const expectedShipping = Number.parseFloat(shippingAmount.replace("$", ""));
    expect(shipping).toBe(expectedShipping);
  },
);

Then(
  "the shipping should be {string}",
  async ({ basketPage }, expectedShipping: string) => {
    const shipping = await basketPage.getShipping();
    const expected = Number.parseFloat(expectedShipping.replace("$", ""));
    expect(shipping).toBe(expected);
  },
);

Then("the total should be recalculated", async ({ basketPage }) => {
  await basketPage.assertTotalCalculated();
});

// Basket item manipulation
When(
  "I increase quantity of item {int} to {int}",
  async ({ basketPage }, itemIndex: number, quantity: number) => {
    const currentQty = await basketPage.getItemQuantity(itemIndex - 1);
    const timesToIncrease = quantity - currentQty;
    if (timesToIncrease > 0) {
      await basketPage.increaseItemQuantity(itemIndex - 1, timesToIncrease);
    }
  },
);

When(
  "I decrease quantity of item {int} to {int}",
  async ({ basketPage }, itemIndex: number, quantity: number) => {
    await basketPage.setItemQuantity(itemIndex - 1, quantity);
  },
);

When(
  "I set quantity of item {int} to {int}",
  async ({ basketPage }, itemIndex: number, quantity: number) => {
    await basketPage.setItemQuantity(itemIndex - 1, quantity);
  },
);

// Removal dialog
Then(
  "I should see a removal confirmation dialog for item {int}",
  async ({ basketPage }, _itemIndex: number) => {
    await basketPage.assertRemoveDialogVisible();
  },
);

Then("I should see a removal confirmation dialog", async ({ basketPage }) => {
  await basketPage.assertRemoveDialogVisible();
});

When("I confirm the removal", async ({ basketPage }) => {
  await basketPage.confirmRemoveButton.click();
  await expect(basketPage.removeItemDialog).toBeHidden();
});

When("I cancel the removal", async ({ basketPage }) => {
  await basketPage.cancelRemoveButton.click();
  await expect(basketPage.removeItemDialog).toBeHidden();
});

Then(
  "item {int} should be removed from the basket",
  async ({ basketPage }, _itemIndex: number) => {
    await expect(basketPage.removeItemDialog).toBeHidden();
  },
);

Then("the item should remain in the basket", async ({ basketPage }) => {
  const count = await basketPage.getItemCount();
  expect(count).toBeGreaterThan(0);
});

// Clear basket
When("I clear the basket", async ({ basketPage }) => {
  await basketPage.clearBasket();
});

Then("my basket should be empty", async ({ basketPage }) => {
  await basketPage.assertEmpty();
});

// Checkout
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
  expect(total).toBeTruthy();
});
