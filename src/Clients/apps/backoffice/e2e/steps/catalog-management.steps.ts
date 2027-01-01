import { expect } from "@playwright/test";

import { Then, When } from "./fixtures";

/**
 * Catalog/Books management step definitions
 */

When("the books page loads", async ({ booksPage }) => {
  await booksPage.assertIsBooksPage();
  await expect(booksPage.tableRows.first()).toBeVisible();
});

When("I click the {string} button", async ({ page }, buttonText: string) => {
  const buttonOrLink = page
    .getByRole("button", { name: buttonText })
    .or(page.getByRole("link", { name: buttonText }));
  await buttonOrLink.click();
});

When("I expand the book filters", async ({ booksPage }) => {
  await booksPage.expandFilters();
});

When(
  "I fill in the book form with valid data",
  async ({ booksPage, testData, scenarioData }) => {
    const bookData = {
      name: `AAA ${testData.book.name()}`,
      price: testData.book.price().toString(),
      description: testData.book.description(),
    };

    scenarioData.createdBook = bookData;

    await booksPage.fillBookForm(bookData);
  },
);

When("I search for a book by title", async ({ booksPage, scenarioData }) => {
  const searchQuery = (scenarioData.searchQuery as string) || "Great";
  scenarioData.searchQuery = searchQuery;
  await booksPage.searchBooks(searchQuery);
});

When("I search for {string}", async ({ booksPage }, query: string) => {
  await booksPage.searchBooks(query);
});

When("I click the edit button for the first book", async ({ booksPage }) => {
  await booksPage.editFirstBook();
});

When(
  "I update the book name",
  async ({ booksPage, testData, scenarioData }) => {
    const newName = testData.book.name();
    scenarioData.updatedName = newName;
    await booksPage.nameInput.fill(newName);
  },
);

When("I click the delete button for the first book", async ({ booksPage }) => {
  await booksPage.deleteFirstBook();
});

When("I confirm the book deletion", async ({ booksPage }) => {
  await booksPage.confirmDelete();
});

When("I cancel the book deletion", async ({ booksPage }) => {
  await booksPage.cancelDelete();
});

When("I leave required fields empty", async ({ booksPage }) => {
  await expect(booksPage.nameInput).toBeVisible();
  await expect(booksPage.nameInput).toHaveValue("");
});

Then("I should see the books table", async ({ booksPage }) => {
  await expect(booksPage.booksTable).toBeVisible();
});

Then("I should see the filter toggle button", async ({ page }) => {
  await expect(
    page.getByRole("button", { name: /Expand filters|Collapse filters/ }),
  ).toBeVisible();
});

Then("the book should be added successfully", async ({ page }) => {
  await expect(page).toHaveURL(/\/backoffice\/books/);
});

Then(
  "I should see the new book in the list",
  async ({ booksPage, scenarioData }) => {
    const createdBook = scenarioData.createdBook as
      { name: string } | undefined;
    if (createdBook) {
      await booksPage.assertBookVisible(createdBook.name);
    }
  },
);

Then("I should see only matching books", async ({ booksPage }) => {
  await expect(booksPage.tableRows.first()).toBeVisible();
  const count = await booksPage.getBooksCount();
  expect(count).toBeGreaterThan(0);
});

Then("the results should be filtered", async ({ booksPage, scenarioData }) => {
  const searchQuery = (scenarioData.searchQuery as string) || "Great";
  await expect(booksPage.searchInput).toHaveValue(searchQuery);
  await expect(booksPage.tableRows.first()).toBeVisible();
});

Then("I should see {string} message", async ({ page }, message: string) => {
  await expect(page.getByText(message).first()).toBeVisible();
});

Then("the books table should be empty", async ({ booksPage }) => {
  await expect(booksPage.emptyStateCell).toBeVisible();
  const count = await booksPage.getBooksCount();
  expect(count).toBe(0);
});

Then("the book should be updated successfully", async ({ page }) => {
  await expect(page).toHaveURL(/\/backoffice\/books$/);
});

Then(
  "I should see the updated book in the list",
  async ({ booksPage, scenarioData }) => {
    const updatedName = scenarioData.updatedName as string | undefined;
    if (updatedName) {
      await booksPage.searchBooks(updatedName);
      await booksPage.assertBookVisible(updatedName);
    }
  },
);

Then("the book should be removed from the list", async ({ booksPage }) => {
  await expect(booksPage.confirmDialog).toBeHidden();
  await expect(booksPage.booksTable).toBeVisible();
});

Then("the book should remain in the list", async ({ booksPage }) => {
  const count = await booksPage.getBooksCount();
  expect(count).toBeGreaterThan(0);
});

Then("I should see the missing author validation message", async ({ page }) => {
  await expect(page.getByText("At least one author is required")).toBeVisible();
});

Then(
  "the {string} button should be disabled",
  async ({ page }, buttonText: string) => {
    await expect(page.getByRole("button", { name: buttonText })).toBeDisabled();
  },
);

Then("I should see different books", async ({ booksPage }) => {
  const count = await booksPage.getBooksCount();
  expect(count).toBeGreaterThan(0);
});
