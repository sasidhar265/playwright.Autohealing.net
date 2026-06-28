namespace EndToEnd.AI_Automation.Tests.Framework.Diagnostics;

/// <summary>
/// Builds failure classifications, root-cause summaries, and auto-fix suggestions for failed scenarios.
/// </summary>
public static class FailureAnalyzer
{
    /// <summary>
    /// Classifies a test exception into a high-level failure category.
    /// </summary>
    public static string Classify(Exception exception)
    {
        var message = exception.ToString();

        if (message.Contains("Timeout", StringComparison.OrdinalIgnoreCase))
        {
            return "Timeout or flaky wait";
        }

        if (message.Contains("Locator", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("selector", StringComparison.OrdinalIgnoreCase))
        {
            return "Locator or page object issue";
        }

        if (message.Contains("HttpRequestException", StringComparison.OrdinalIgnoreCase))
        {
            return "API or environment connectivity issue";
        }

        return "Product, data, or assertion issue";
    }

    /// <summary>
    /// Builds the structured root-cause model used by text and JSON Allure attachments.
    /// </summary>
    public static RootCauseAnalysis BuildRootCauseAnalysis(
        Exception exception,
        string scenarioTitle,
        IEnumerable<string> tags,
        string? currentUrl = null,
        string? pageTitle = null,
        string? apiMethod = null,
        Uri? apiRequestUri = null,
        int? apiStatusCode = null,
        string? apiBody = null)
    {
        var tagList = tags.ToArray();
        var classification = Classify(exception);
        var exceptionType = exception.GetType().FullName ?? exception.GetType().Name;
        var likelyRootCause = GetLikelyRootCause(classification, exception);
        var autoFix = BuildAutoFixSuggestion(
            exception,
            scenarioTitle,
            classification,
            apiStatusCode);

        return new RootCauseAnalysis
        {
            Scenario = new ScenarioFailureContext
            {
                Name = scenarioTitle,
                Tags = tagList.Select(tag => "@" + tag).ToArray()
            },
            Classification = new FailureClassification
            {
                Category = classification,
                LikelyRootCause = likelyRootCause,
                RecommendedChecks = GetRecommendedChecks(classification)
            },
            Failure = new FailureDetails
            {
                ExceptionType = exceptionType,
                Message = exception.Message,
                StackTrace = exception.ToString()
            },
            AutoFix = autoFix,
            Evidence = new FailureEvidence
            {
                CurrentUrl = currentUrl,
                PageTitle = pageTitle,
                ApiRequest = string.IsNullOrWhiteSpace(apiMethod) && apiRequestUri is null
                    ? null
                    : $"{apiMethod} {apiRequestUri}",
                ApiStatusCode = apiStatusCode,
                ApiResponsePreview = string.IsNullOrWhiteSpace(apiBody) ? null : Truncate(apiBody, 1000)
            }
        };
    }

    /// <summary>
    /// Creates the best available auto-fix recommendation from the failure category and runtime evidence.
    /// </summary>
    private static AutoFixSuggestion BuildAutoFixSuggestion(
        Exception exception,
        string scenarioTitle,
        string classification,
        int? apiStatusCode)
    {
        var message = exception.ToString();

        if (classification == "Product, data, or assertion issue" &&
            apiStatusCode is not null &&
            TryExtractExpectedStatusCode(message, out var expectedStatusCode) &&
            expectedStatusCode != apiStatusCode)
        {
            return new AutoFixSuggestion
            {
                Confidence = "High",
                Summary = $"Update the test expectation from HTTP {expectedStatusCode} to HTTP {apiStatusCode}.",
                RootCause = "The API request completed successfully, but the scenario expected a different status code than the actual response.",
                SuggestedPatch = $"""
                File: tests/EndToEnd.AI_Automation.Tests/Features/ApiPosts.feature
                Scenario: {scenarioTitle}

                Replace:
                  Then the API response status code should be {expectedStatusCode}

                With:
                  Then the API response status code should be {apiStatusCode}
                """,
                ValidationCommand = "dotnet test EndToEnd.AI_Automation.sln --filter \"Category=api\""
            };
        }

        return classification switch
        {
            "API or environment connectivity issue" => new AutoFixSuggestion
            {
                Confidence = "Medium",
                Summary = "Check API base URL and network configuration before changing test assertions.",
                RootCause = "The request failed before the test could validate a stable response.",
                SuggestedPatch = "Verify E2E_Api__BaseUrl or tests/EndToEnd.AI_Automation.Tests/appsettings.json points to a reachable API endpoint.",
                ValidationCommand = "dotnet test EndToEnd.AI_Automation.sln --filter \"Category=api\""
            },
            "Locator or page object issue" => new AutoFixSuggestion
            {
                Confidence = "Medium",
                Summary = "Update the page object locator or fallback locator based on the current DOM.",
                RootCause = "The UI locator did not match the page state captured during the run.",
                SuggestedPatch = "Open the attached Playwright trace, inspect the current selector, and update the matching locator definition.",
                ValidationCommand = "dotnet test EndToEnd.AI_Automation.sln --filter \"Category=ui\""
            },
            "Timeout or flaky wait" => new AutoFixSuggestion
            {
                Confidence = "Medium",
                Summary = "Replace the brittle wait with a condition tied to the expected UI or API state.",
                RootCause = "The expected condition did not complete before the configured timeout.",
                SuggestedPatch = "Use an assertion or wait that targets the final page state instead of waiting for a broad timeout.",
                ValidationCommand = "dotnet test EndToEnd.AI_Automation.sln"
            },
            _ => new AutoFixSuggestion
            {
                Confidence = "Low",
                Summary = "Review the assertion, attached evidence, and test data before applying a code change.",
                RootCause = "The failure needs human confirmation before deciding whether the product or the test expectation is wrong.",
                SuggestedPatch = "Compare actual runtime evidence against the scenario expectation, then update either the product behavior or the test expectation.",
                ValidationCommand = "dotnet test EndToEnd.AI_Automation.sln"
            }
        };
    }

    /// <summary>
    /// Extracts the expected HTTP status code from an NUnit assertion message.
    /// </summary>
    private static bool TryExtractExpectedStatusCode(string message, out int expectedStatusCode)
    {
        const string expectedMarker = "Expected:";
        expectedStatusCode = 0;

        var expectedIndex = message.IndexOf(expectedMarker, StringComparison.OrdinalIgnoreCase);
        if (expectedIndex < 0)
        {
            return false;
        }

        var afterExpected = message[(expectedIndex + expectedMarker.Length)..];
        var digits = new string(afterExpected.SkipWhile(character => !char.IsDigit(character)).TakeWhile(char.IsDigit).ToArray());
        return int.TryParse(digits, out expectedStatusCode);
    }

    /// <summary>
    /// Produces a human-readable likely root cause for the classification.
    /// </summary>
    private static string GetLikelyRootCause(string classification, Exception exception)
    {
        var message = exception.ToString();

        if (classification == "Timeout or flaky wait")
        {
            return "The expected UI/API condition did not complete within the configured timeout. This is usually caused by a slow dependency, incorrect wait condition, or an element/state that never appeared.";
        }

        if (classification == "Locator or page object issue")
        {
            return "The automation could not resolve the expected selector or locator. The page object may be stale, the UI changed, or the application did not navigate to the expected state.";
        }

        if (classification == "API or environment connectivity issue")
        {
            return "The API request failed before a valid response could be processed. Check service availability, DNS/network access, base URL configuration, and TLS/proxy settings.";
        }

        if (message.Contains("Expected", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("Assert", StringComparison.OrdinalIgnoreCase))
        {
            return "The application returned a result that did not match the expected assertion. This points to a product behavior change, test data mismatch, or an outdated expected value.";
        }

        return "The failure does not match a more specific known automation category. Review the exception, attached evidence, and test data to separate product behavior from framework issues.";
    }

    /// <summary>
    /// Returns diagnostic checks appropriate for the failure classification.
    /// </summary>
    private static string[] GetRecommendedChecks(string classification)
    {
        return classification switch
        {
            "Timeout or flaky wait" =>
            [
                "Open the Playwright trace and verify the last visible page state.",
                "Confirm the configured timeout is appropriate for the environment.",
                "Check whether the test waits for the right element or network condition."
            ],
            "Locator or page object issue" =>
            [
                "Compare the failing selector against the current DOM in the trace.",
                "Check recent UI changes and update fallback locators if needed.",
                "Verify the page actually navigated to the expected screen before the assertion."
            ],
            "API or environment connectivity issue" =>
            [
                "Confirm the API base URL is reachable from the test runner.",
                "Check response status, headers, and body attachments.",
                "Validate environment variables that override API configuration."
            ],
            _ =>
            [
                "Compare the actual result in attachments with the scenario expectation.",
                "Check test data preconditions and environment configuration.",
                "Review the full exception stack for the first failing assertion or framework call."
            ]
        };
    }

    /// <summary>
    /// Truncates long evidence values so report attachments stay readable.
    /// </summary>
    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength
            ? value
            : value[..maxLength] + "...";
    }
}

/// <summary>
/// Structured root-cause report attached to failed scenarios.
/// </summary>
public sealed class RootCauseAnalysis
{
    /// <summary>Gets scenario metadata for the failed test.</summary>
    public ScenarioFailureContext Scenario { get; init; } = new();

    /// <summary>Gets classification details and recommended diagnostics.</summary>
    public FailureClassification Classification { get; init; } = new();

    /// <summary>Gets exception details captured from the failed scenario.</summary>
    public FailureDetails Failure { get; init; } = new();

    /// <summary>Gets the suggested repair for the failed scenario.</summary>
    public AutoFixSuggestion AutoFix { get; init; } = new();

    /// <summary>Gets runtime evidence collected from UI and API contexts.</summary>
    public FailureEvidence Evidence { get; init; } = new();

    /// <summary>
    /// Renders the structured root-cause report as readable text for Allure.
    /// </summary>
    public string ToText()
    {
        var evidence = Evidence.ToText();
        var checks = string.Join(Environment.NewLine, Classification.RecommendedChecks.Select((check, index) => $"{index + 1}. {check}"));

        return $"""
        Root Cause Analysis
        ===================

        Scenario
        --------
        Name: {Scenario.Name}
        Tags: {string.Join(", ", Scenario.Tags)}

        Classification
        --------------
        Category: {Classification.Category}
        Likely root cause: {Classification.LikelyRootCause}

        Failure
        -------
        Exception type: {Failure.ExceptionType}
        Message: {Failure.Message}

        Evidence
        --------
        {evidence}

        Recommended next checks
        -----------------------
        {checks}

        Suggested auto fix
        ------------------
        Confidence: {AutoFix.Confidence}
        Summary: {AutoFix.Summary}
        Root cause: {AutoFix.RootCause}
        Patch:
        {AutoFix.SuggestedPatch}
        Validation: {AutoFix.ValidationCommand}

        Full exception
        --------------
        {Failure.StackTrace}
        """;
    }
}

/// <summary>
/// Scenario-level metadata included in failure analysis.
/// </summary>
public sealed class ScenarioFailureContext
{
    /// <summary>Gets the Reqnroll scenario name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets scenario tags formatted for display.</summary>
    public string[] Tags { get; init; } = [];
}

/// <summary>
/// Classification and recommended checks for a failure.
/// </summary>
public sealed class FailureClassification
{
    /// <summary>Gets the high-level failure category.</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>Gets the likely root cause explanation.</summary>
    public string LikelyRootCause { get; init; } = string.Empty;

    /// <summary>Gets recommended diagnostic actions.</summary>
    public string[] RecommendedChecks { get; init; } = [];
}

/// <summary>
/// Exception details collected from the test framework.
/// </summary>
public sealed class FailureDetails
{
    /// <summary>Gets the fully qualified exception type.</summary>
    public string ExceptionType { get; init; } = string.Empty;

    /// <summary>Gets the exception message.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>Gets the complete exception stack trace.</summary>
    public string StackTrace { get; init; } = string.Empty;
}

/// <summary>
/// Suggested repair generated from the failure and captured evidence.
/// </summary>
public sealed class AutoFixSuggestion
{
    /// <summary>Gets the confidence level for the suggested fix.</summary>
    public string Confidence { get; init; } = string.Empty;

    /// <summary>Gets a one-line summary of the suggested fix.</summary>
    public string Summary { get; init; } = string.Empty;

    /// <summary>Gets the reason the fix was suggested.</summary>
    public string RootCause { get; init; } = string.Empty;

    /// <summary>Gets a concrete patch instruction or implementation note.</summary>
    public string SuggestedPatch { get; init; } = string.Empty;

    /// <summary>Gets the command that should validate the suggested fix.</summary>
    public string ValidationCommand { get; init; } = string.Empty;

    /// <summary>
    /// Renders the suggested fix as readable text for Allure.
    /// </summary>
    public string ToText()
    {
        return $"""
        Auto Fix Suggestion
        ===================

        Confidence: {Confidence}
        Summary: {Summary}

        Root cause
        ----------
        {RootCause}

        Suggested patch
        ---------------
        {SuggestedPatch}

        Validation
        ----------
        {ValidationCommand}
        """;
    }
}

/// <summary>
/// Runtime evidence captured while diagnosing a failed scenario.
/// </summary>
public sealed class FailureEvidence
{
    /// <summary>Gets the current browser URL, when a UI page is available.</summary>
    public string? CurrentUrl { get; init; }

    /// <summary>Gets the current browser page title, when a UI page is available.</summary>
    public string? PageTitle { get; init; }

    /// <summary>Gets the API request summary, when an API call was captured.</summary>
    public string? ApiRequest { get; init; }

    /// <summary>Gets the API response status code, when an API call was captured.</summary>
    public int? ApiStatusCode { get; init; }

    /// <summary>Gets a truncated API response body preview.</summary>
    public string? ApiResponsePreview { get; init; }

    /// <summary>Gets evidence capture issues that occurred while preserving the original failure.</summary>
    public string[] EvidenceCaptureIssues { get; set; } = [];

    /// <summary>
    /// Renders captured evidence as readable text for root-cause attachments.
    /// </summary>
    public string ToText()
    {
        var lines = new List<string>();

        AddIfPresent(lines, "Current URL", CurrentUrl);
        AddIfPresent(lines, "Page title", PageTitle);
        AddIfPresent(lines, "API request", ApiRequest);

        if (ApiStatusCode is not null)
        {
            lines.Add($"API status code: {ApiStatusCode}");
        }

        AddIfPresent(lines, "API response preview", ApiResponsePreview);

        foreach (var issue in EvidenceCaptureIssues)
        {
            lines.Add($"Evidence capture issue: {issue}");
        }

        return lines.Count == 0
            ? "No additional runtime evidence was available beyond the exception and Allure step timeline."
            : string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// Adds a labelled evidence line when a value is present.
    /// </summary>
    private static void AddIfPresent(ICollection<string> lines, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            lines.Add($"{label}: {value}");
        }
    }
}
