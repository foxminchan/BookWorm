import { expect } from "@playwright/test";

import { expectTableColumns, Then, When } from "./fixtures";

/**
 * Webhook management step definitions
 */

When("the webhooks page loads", async ({ webhooksPage }) => {
  await webhooksPage.assertIsWebhooksPage();
});

When(
  "I create a new webhook subscription",
  async ({ webhooksPage, testData }) => {
    await webhooksPage.createSubscription(
      testData.webhook.name(),
      testData.webhook.targetUrl(),
    );
  },
);

When(
  "I rotate the secret for the first webhook subscription",
  async ({ webhooksPage }) => {
    await webhooksPage.rotateFirstSecret();
  },
);

When(
  "I click the delete button for the first webhook subscription",
  async ({ webhooksPage }) => {
    await webhooksPage.deleteFirstSubscription();
  },
);

When(
  "I confirm the webhook subscription deletion",
  async ({ webhooksPage }) => {
    await webhooksPage.confirmDelete();
  },
);

When(
  "I open deliveries for the first webhook subscription",
  async ({ webhooksPage }) => {
    await webhooksPage.openFirstSubscriptionDeliveries();
  },
);

When("I replay the first failed delivery", async ({ webhooksPage }) => {
  await webhooksPage.replayFirstFailedDelivery();
});

Then("I should see the webhooks table", async ({ webhooksPage }) => {
  await expect(webhooksPage.table).toBeVisible();
});

Then(
  "I should see webhook Name, Target URL, Events, Secret, and Status columns",
  async ({ page }) => {
    await expectTableColumns(page, [
      "Name",
      "Target URL",
      "Events",
      "Secret",
      "Status",
    ]);
  },
);

Then(
  "I should see the one-time signing secret dialog",
  async ({ webhooksPage }) => {
    await expect(webhooksPage.secretDialog).toBeVisible();
    await expect(webhooksPage.secretInput).toHaveValue(/^whsec_/);
  },
);

Then("I can dismiss the signing secret dialog", async ({ webhooksPage }) => {
  await webhooksPage.secretDoneButton.click();
  await expect(webhooksPage.secretDialog).toBeHidden();
});
