@security
@auth
@p0
Feature: Commerce Route Protection
  As a platform owner
  I want protected commerce routes to require authentication
  So that unauthenticated users are redirected to login

  Scenario Outline: Unauthenticated user is redirected to login from protected routes
    Given I am not logged in
    When I visit "<route>"
    Then I should be redirected to login with callbackUrl "<route>"

    Examples:
      | route                  |
      | /basket                |
      | /account               |
      | /account/orders        |
      | /checkout/confirmation |
