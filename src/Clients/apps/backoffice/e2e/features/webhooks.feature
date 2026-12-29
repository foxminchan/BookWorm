@ordering
@webhooks
@p2
Feature: Webhook Subscriptions Management
  As an admin
  I want to manage partner webhook subscriptions and deliveries
  So that partners reliably receive signed order lifecycle events

  Background:
    Given the backoffice application is running
    And I am logged in as an admin
    And I am on the webhooks page

  @smoke
  @view-webhooks
  Scenario: View list of webhook subscriptions
    When the webhooks page loads
    Then I should see the webhooks table
    And I should see webhook Name, Target URL, Events, Secret, and Status columns

  @create-webhook
  Scenario: Create a webhook subscription and reveal its signing secret
    When I create a new webhook subscription
    Then I should see the one-time signing secret dialog
    And I can dismiss the signing secret dialog

  @rotate-secret
  Scenario: Rotate a webhook subscription signing secret
    When I rotate the secret for the first webhook subscription
    Then I should see the one-time signing secret dialog

  @delete-webhook
  Scenario: Delete a webhook subscription with confirmation
    When I click the delete button for the first webhook subscription
    Then I should see a confirmation dialog
    When I confirm the webhook subscription deletion
    Then I should see a success message

  @replay-delivery
  Scenario: View webhook deliveries and replay a failed delivery
    When I open deliveries for the first webhook subscription
    And I replay the first failed delivery
    Then I should see a success message
