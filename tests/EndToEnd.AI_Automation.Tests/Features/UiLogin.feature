Feature: UI login
  As an end user
  I want to sign in through the browser
  So that critical UI journeys are covered end to end

  @ui @smoke
  Scenario: Valid user can log in
    Given I open the application
    When I log in with username "standard_user" and password "secret_sauce"
    Then I should see the products page

  @ui
  Scenario: Invalid user sees a login error
    Given I open the application
    When I log in with username "locked_out_user" and password "secret_sauce"
    Then I should see a login error containing "locked out"
