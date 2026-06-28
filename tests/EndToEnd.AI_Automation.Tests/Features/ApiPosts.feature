Feature: API posts
  As a service consumer
  I want API contract checks
  So that backend behavior is validated with the same BDD framework

  @api @smoke
  Scenario: Retrieve a post by id
    When I request post 1
    Then the API response status code should be 200
    And the post response should contain user id 1

  @api
  Scenario: Missing post returns not found
    When I request post 999999
    Then the API response status code should be 404

  @api @intentional_failure
  Scenario: Intentional failure shows auto fix suggestion
    When I request post 1
    Then the API response status code should be 201
