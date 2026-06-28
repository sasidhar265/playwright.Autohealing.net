using System.Text.Json;
using Allure.Net.Commons;
using EndToEnd.AI_Automation.Tests.Framework.Api;
using EndToEnd.AI_Automation.Tests.Framework.Api.Models;
using EndToEnd.AI_Automation.Tests.Framework.Reporting;
using Reqnroll;

namespace EndToEnd.AI_Automation.Tests.Bdd.Steps;

/// <summary>
/// Step definitions for JSONPlaceholder post API contract scenarios.
/// </summary>
[Binding]
public sealed class ApiPostSteps
{
    private readonly HttpClient _client;
    private readonly ApiScenarioContext _apiContext;

    /// <summary>
    /// Creates API post steps with the scenario-scoped HttpClient and API context.
    /// </summary>
    public ApiPostSteps(HttpClient client, ApiScenarioContext apiContext)
    {
        _client = client;
        _apiContext = apiContext;
    }

    /// <summary>
    /// Sends a GET request for a post and attaches request/response evidence to Allure.
    /// </summary>
    [When("I request post {int}")]
    public async Task WhenIRequestPost(int postId)
    {
        AllureApi.AddTestParameter("postId", postId);

        var startedAt = DateTimeOffset.UtcNow;
        var response = await _client.GetAsync($"/posts/{postId}");
        var duration = DateTimeOffset.UtcNow - startedAt;

        _apiContext.Method = "GET";
        _apiContext.RequestUri = response.RequestMessage?.RequestUri;
        _apiContext.StatusCode = response.StatusCode;
        _apiContext.Body = await response.Content.ReadAsStringAsync();
        _apiContext.Duration = duration;
        _apiContext.ResponseHeaders = response.Headers
            .Concat(response.Content.Headers)
            .ToDictionary(header => header.Key, header => header.Value.ToArray());

        AllureReporting.AddJsonAttachment("API exchange", new
        {
            request = new
            {
                method = _apiContext.Method,
                uri = _apiContext.RequestUri?.ToString()
            },
            response = new
            {
                statusCode = (int)_apiContext.StatusCode,
                reasonPhrase = response.ReasonPhrase,
                durationMs = Math.Round(_apiContext.Duration.TotalMilliseconds, 2),
                headers = _apiContext.ResponseHeaders
            }
        });

        if (!string.IsNullOrWhiteSpace(_apiContext.Body))
        {
            AllureReporting.AddTextAttachment("API response body", _apiContext.Body);
        }
    }

    /// <summary>
    /// Verifies the latest API response status code.
    /// </summary>
    [Then("the API response status code should be {int}")]
    public void ThenTheApiResponseStatusCodeShouldBe(int expectedStatusCode)
    {
        Assert.That((int)_apiContext.StatusCode, Is.EqualTo(expectedStatusCode), _apiContext.Body);
    }

    /// <summary>
    /// Deserializes the latest post response and verifies the expected user id.
    /// </summary>
    [Then("the post response should contain user id {int}")]
    public void ThenThePostResponseShouldContainUserId(int expectedUserId)
    {
        Assert.That(_apiContext.Body, Is.Not.Null.And.Not.Empty);

        var post = JsonSerializer.Deserialize<PostResponse>(_apiContext.Body!);
        Assert.That(post, Is.Not.Null);
        Assert.That(post!.UserId, Is.EqualTo(expectedUserId));
    }
}
