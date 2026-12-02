@critical
@basket
@checkout
@p0
Feature: Basket Management and Checkout
  As an authenticated customer
  I want to manage items in my basket and complete checkout
  So that I can place an order

  Background:
    Given the commerce application is running
    And I am logged in as a customer

  @smoke
  Scenario: View basket items and calculated totals
    Given I am on the basket page
    Then I should see at least 1 item in the basket
    And the subtotal should be calculated correctly
    And the shipping should be "$5.00"
    And the total should be recalculated

  @quantity
  Scenario: Update item quantity and save changes
    Given I am on the basket page
    When I set quantity of item 1 to 3
    And I click "Save Changes"
    Then the subtotal should be calculated correctly
    And the total should be recalculated

  @validation
  Scenario: Zero quantity triggers removal confirmation and can be cancelled
    Given I am on the basket page
    When I set quantity of item 1 to 0
    And I click "Save Changes"
    Then I should see a removal confirmation dialog

    When I cancel the removal
    Then the item should remain in the basket

  @quantity
  Scenario: Confirming zero quantity removes item from basket
    Given I am on the basket page
    And I note the current basket item count
    When I set quantity of item 1 to 0
    And I click "Save Changes"
    Then I should see a removal confirmation dialog

    When I confirm the removal
    Then the basket item count should decrease by 1
    And the total should be recalculated

  @smoke
  Scenario: Successful checkout from basket to confirmation
    Given I am on the basket page
    When I click "Checkout"
    Then I should be redirected to the confirmation page
    And I should see a success message with order ID
    And I should see the order total

  @clear-basket
  Scenario: Clear entire basket prevents checkout
    Given I am on the basket page
    When I clear the basket
    Then my basket should be empty
    And I should see "Your basket is empty" message
    And I should see "Explore the Collection" link
    And there should be no checkout button visible
