@a11y
@p2
Feature: Commerce Accessibility Compliance
  As a customer using assistive technology
  I want all commerce pages to meet WCAG 2.1 AA standards
  So that I can complete my purchases independently

  Background:
    Given the commerce application is running
    And I am logged in as a customer

  Scenario Outline: No critical or serious accessibility violations on commerce pages
    When I navigate to "<route>"
    Then the page should have no critical or serious accessibility violations

    Examples:
      | route           |
      | /basket         |
      | /account        |
      | /account/orders |
