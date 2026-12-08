@catalog
@taxonomy
@p1
Feature: Catalog Taxonomy Management
  As an admin
  I want to manage book authors, categories, and publishers
  So that books can be accurately classified in the catalog

  Background:
    Given the backoffice application is running
    And I am logged in as an admin

  @smoke
  @view-taxonomy
  Scenario Outline: View taxonomy listing and table columns
    When I open the "<entity>" management page
    Then I should see the "<entity>" management table with columns
    And I should see at least one item in the taxonomy table

    Examples:
      | entity    |
      | Author    |
      | Category  |
      | Publisher |

  @create-taxonomy
  @validation
  Scenario Outline: Create a new taxonomy item via modal dialog
    Given I am on the "<entity>" management page
    When I open the create "<entity>" dialog
    Then the "Create" button should be disabled
    When I submit a unique "<entity>" name
    Then I should see a success message
    And the created "<entity>" should appear in the table

    Examples:
      | entity    |
      | Author    |
      | Category  |
      | Publisher |

  @update-taxonomy
  Scenario: Edit an existing author inline and cancel inline edit
    Given I am on the "Author" management page
    When I start editing the first taxonomy item
    And I cancel the inline edit
    Then the original taxonomy item name should remain unchanged

    When I start editing the first taxonomy item
    And I save a unique updated taxonomy name
    Then I should see a success message
    And the updated taxonomy item should appear in the table

  @delete-taxonomy
  Scenario: Delete a category with confirmation
    Given I am on the "Category" management page
    When I request deletion for the first taxonomy item
    Then I should see a confirmation dialog
    When I confirm the taxonomy deletion
    Then I should see a success message
    And the deleted taxonomy item should no longer appear in the table

  @delete-taxonomy
  @cancel
  Scenario: Cancel publisher deletion
    Given I am on the "Publisher" management page
    When I request deletion for the first taxonomy item
    Then I should see a confirmation dialog
    When I cancel the taxonomy deletion
    Then the target taxonomy item should remain in the table
