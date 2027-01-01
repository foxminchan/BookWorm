import { expect, Locator, Page } from "@playwright/test";

import { BasePage } from "./BasePage";

/**
 * Webhooks Management Page Object
 * Handles /backoffice/webhooks and /backoffice/webhooks/[id]
 */
export class WebhooksPage extends BasePage {
  constructor(page: Page) {
    super(page);
  }

  get pageHeading(): Locator {
    return this.page.getByRole("heading", { name: "Webhooks" });
  }

  get table(): Locator {
    return this.page.getByRole("table");
  }

  get tableRows(): Locator {
    return this.table.locator("tbody tr");
  }

  get newSubscriptionButton(): Locator {
    return this.page.getByRole("button", { name: "New Subscription" });
  }

  get nameInput(): Locator {
    return this.page.locator("#webhook-name");
  }

  get targetUrlInput(): Locator {
    return this.page.locator("#webhook-target-url");
  }

  get submitSubscriptionButton(): Locator {
    return this.page.getByRole("button", { name: "Create Subscription" });
  }

  get secretDialog(): Locator {
    return this.page.getByRole("dialog").filter({ has: this.secretInput });
  }

  get secretInput(): Locator {
    return this.page.locator("#webhook-signing-secret");
  }

  get secretDoneButton(): Locator {
    return this.secretDialog.getByRole("button", { name: "Done" });
  }

  get rotateSecretButtons(): Locator {
    return this.page.locator('button[aria-label^="Rotate secret for "]');
  }

  get deleteButtons(): Locator {
    return this.page.locator('button[aria-label^="Delete "]');
  }

  get viewDeliveriesLinks(): Locator {
    return this.page.locator('a[aria-label^="View deliveries for "]');
  }

  get confirmDialog(): Locator {
    return this.page.getByRole("alertdialog");
  }

  get confirmDeleteButton(): Locator {
    return this.confirmDialog.getByRole("button", { name: "Delete" });
  }

  get replayButtons(): Locator {
    return this.page.getByRole("button", { name: "Replay" });
  }

  async navigate(): Promise<void> {
    await this.goto("/webhooks");
    await expect(this.pageHeading).toBeVisible();
  }

  async assertIsWebhooksPage(): Promise<void> {
    await expect(this.pageHeading).toBeVisible();
  }

  async createSubscription(name: string, targetUrl: string): Promise<void> {
    await this.newSubscriptionButton.click();
    await expect(this.nameInput).toBeVisible();
    await this.nameInput.fill(name);
    await this.targetUrlInput.fill(targetUrl);
    await this.submitSubscriptionButton.click();
  }

  async rotateFirstSecret(): Promise<void> {
    await this.rotateSecretButtons.first().click();
  }

  async deleteFirstSubscription(): Promise<void> {
    await this.deleteButtons.first().click();
    await expect(this.confirmDialog).toBeVisible();
  }

  async confirmDelete(): Promise<void> {
    await this.confirmDeleteButton.click();
    await expect(this.confirmDialog).toBeHidden();
  }

  async openFirstSubscriptionDeliveries(): Promise<void> {
    await this.viewDeliveriesLinks.first().click();
    await expect(this.table).toBeVisible();
  }

  async replayFirstFailedDelivery(): Promise<void> {
    await this.replayButtons.first().click();
  }
}
