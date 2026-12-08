import { expect } from "@playwright/test";

import { Then, When } from "./fixtures";

/**
 * Authentication step definitions
 */

When("I open the user menu", async ({ dashboardPage }) => {
  await dashboardPage.openUserMenu();
});

When("I click log out in the user menu", async ({ dashboardPage }) => {
  await dashboardPage.clickLogoutMenuItem();
});

When("I click the sidebar logout button", async ({ dashboardPage }) => {
  await dashboardPage.logoutFromSidebar();
});

Then(
  "I should see the authentication required prompt",
  async ({ loginPage }) => {
    await loginPage.assertAuthRequiredDisplayed();
  },
);

Then(
  "Microsoft Entra ID OAuth sign-in should be triggered",
  async ({ scenarioData }) => {
    await expect
      .poll(() => scenarioData.socialSignInRequested, { timeout: 5000 })
      .toBeTruthy();
  },
);

Then("my session should be cleared", async ({ scenarioData }) => {
  await expect
    .poll(() => scenarioData.isAuthenticated, { timeout: 5000 })
    .toBeFalsy();
});

Then("I should see the access denied alert", async ({ page }) => {
  const alert = page.getByRole("alert");
  await expect(alert).toBeVisible();
  await expect(alert.getByText("Access Denied")).toBeVisible();
  await expect(
    alert.getByText(
      "Your account does not have administrator or business user permissions to access BookWorm Backoffice.",
    ),
  ).toBeVisible();
});
