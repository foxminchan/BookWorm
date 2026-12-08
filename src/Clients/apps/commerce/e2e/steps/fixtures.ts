import { test as base, createBdd } from "playwright-bdd";

import {
  AccountPage,
  BasketPage,
  CheckoutConfirmationPage,
  OrderDetailPage,
  OrdersPage,
} from "../pages";

type BddFixtures = {
  basketPage: BasketPage;
  checkoutConfirmationPage: CheckoutConfirmationPage;
  ordersPage: OrdersPage;
  orderDetailPage: OrderDetailPage;
  accountPage: AccountPage;
  scenarioData: Record<string, unknown>;
};

export const test = base.extend<BddFixtures>({
  basketPage: async ({ page }, use) => {
    await use(new BasketPage(page));
  },
  checkoutConfirmationPage: async ({ page }, use) => {
    await use(new CheckoutConfirmationPage(page));
  },
  ordersPage: async ({ page }, use) => {
    await use(new OrdersPage(page));
  },
  orderDetailPage: async ({ page }, use) => {
    await use(new OrderDetailPage(page));
  },
  accountPage: async ({ page }, use) => {
    await use(new AccountPage(page));
  },
  scenarioData: async ({}, use) => {
    await use({});
  },
});

export const { Given, When, Then } = createBdd(test);
