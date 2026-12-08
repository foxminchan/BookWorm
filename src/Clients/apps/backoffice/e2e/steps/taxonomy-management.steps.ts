import { faker } from "@faker-js/faker";
import { expect } from "@playwright/test";

import type { TaxonomyKind } from "../pages/SimpleCatalogPage";
import { Given, Then, When, expectTableColumns } from "./fixtures";

Given(
  "I am on the {string} management page",
  async ({ simpleCatalogPage }, entity: string) => {
    await simpleCatalogPage.navigateTo(entity as TaxonomyKind);
  },
);

When(
  "I open the {string} management page",
  async ({ simpleCatalogPage }, entity: string) => {
    await simpleCatalogPage.navigateTo(entity as TaxonomyKind);
  },
);

Then(
  "I should see the {string} management table with columns",
  async ({ page, simpleCatalogPage }, _entity: string) => {
    await expect(simpleCatalogPage.table).toBeVisible();
    await expectTableColumns(page, ["#", "Name", "Actions"]);
  },
);

Then(
  "I should see at least one item in the taxonomy table",
  async ({ simpleCatalogPage }) => {
    await expect(simpleCatalogPage.tableRows.first()).toBeVisible();
    await expect(simpleCatalogPage.emptyStateCell).toBeHidden();
  },
);

When(
  "I open the create {string} dialog",
  async ({ simpleCatalogPage }, entity: string) => {
    await simpleCatalogPage.openCreateDialog(entity as TaxonomyKind);
  },
);

When(
  "I submit a unique {string} name",
  async ({ simpleCatalogPage, scenarioData }, entity: string) => {
    const uniqueName = `${entity} ${faker.string.alphanumeric(8)}`;
    scenarioData.createdTaxonomyName = uniqueName;
    await simpleCatalogPage.submitCreate(uniqueName);
  },
);

Then(
  "the created {string} should appear in the table",
  async ({ simpleCatalogPage, scenarioData }, _entity: string) => {
    const name = scenarioData.createdTaxonomyName as string;
    await expect(simpleCatalogPage.itemCell(name)).toBeVisible();
  },
);

When(
  "I start editing the first taxonomy item",
  async ({ simpleCatalogPage, scenarioData }) => {
    scenarioData.originalTaxonomyName =
      await simpleCatalogPage.startEditingFirstItem();
  },
);

When("I cancel the inline edit", async ({ simpleCatalogPage }) => {
  await simpleCatalogPage.cancelInlineEdit();
});

Then(
  "the original taxonomy item name should remain unchanged",
  async ({ simpleCatalogPage, scenarioData }) => {
    const originalName = scenarioData.originalTaxonomyName as string;
    await expect(simpleCatalogPage.itemCell(originalName)).toBeVisible();
  },
);

When(
  "I save a unique updated taxonomy name",
  async ({ simpleCatalogPage, scenarioData }) => {
    const updatedName = `Updated ${faker.string.alphanumeric(8)}`;
    scenarioData.updatedTaxonomyName = updatedName;
    await simpleCatalogPage.saveInlineEdit(updatedName);
  },
);

Then(
  "the updated taxonomy item should appear in the table",
  async ({ simpleCatalogPage, scenarioData }) => {
    const updatedName = scenarioData.updatedTaxonomyName as string;
    await expect(simpleCatalogPage.itemCell(updatedName)).toBeVisible();
  },
);

When(
  "I request deletion for the first taxonomy item",
  async ({ simpleCatalogPage, scenarioData }) => {
    scenarioData.deletedTaxonomyName =
      await simpleCatalogPage.requestDeleteFirstItem();
  },
);

When("I confirm the taxonomy deletion", async ({ simpleCatalogPage }) => {
  await simpleCatalogPage.confirmDelete();
});

When("I cancel the taxonomy deletion", async ({ simpleCatalogPage }) => {
  await simpleCatalogPage.cancelDelete();
});

Then(
  "the deleted taxonomy item should no longer appear in the table",
  async ({ simpleCatalogPage, scenarioData }) => {
    const deletedName = scenarioData.deletedTaxonomyName as string;
    await expect(simpleCatalogPage.itemCell(deletedName)).toBeHidden();
  },
);

Then(
  "the target taxonomy item should remain in the table",
  async ({ simpleCatalogPage, scenarioData }) => {
    const targetName = scenarioData.deletedTaxonomyName as string;
    await expect(simpleCatalogPage.itemCell(targetName)).toBeVisible();
  },
);
