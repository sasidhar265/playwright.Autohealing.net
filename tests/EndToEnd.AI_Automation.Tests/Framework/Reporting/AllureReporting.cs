using System.Text;
using System.Text.Json;
using Allure.Net.Commons;

namespace EndToEnd.AI_Automation.Tests.Framework.Reporting;

/// <summary>
/// Thin wrapper around Allure APIs used by steps and hooks.
/// </summary>
public static class AllureReporting
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    /// <summary>
    /// Attaches UTF-8 plain text content to the current Allure test or fixture context.
    /// </summary>
    public static void AddTextAttachment(string name, string content)
    {
        AllureApi.AddAttachment(name, "text/plain", Encoding.UTF8.GetBytes(content), ".txt");
    }

    /// <summary>
    /// Serializes an object as indented JSON and attaches it to Allure.
    /// </summary>
    public static void AddJsonAttachment(string name, object content)
    {
        AllureApi.AddAttachment(name, "application/json", JsonSerializer.SerializeToUtf8Bytes(content, JsonOptions), ".json");
    }

    /// <summary>
    /// Attaches an existing file to Allure when the file exists.
    /// </summary>
    public static void AddFileAttachment(string name, string path, string contentType)
    {
        if (File.Exists(path))
        {
            AllureApi.AddAttachment(name, contentType, path);
        }
    }

    /// <summary>
    /// Adds suite, feature, story, tag, owner, severity, and description metadata to a scenario.
    /// </summary>
    public static void AddScenarioMetadata(string featureTitle, string scenarioTitle, IReadOnlyCollection<string> tags)
    {
        AllureApi.AddParentSuite("End-to-End AI Automation");
        AllureApi.AddSuite(featureTitle);
        AllureApi.AddSubSuite(tags.Contains("ui") ? "UI tests" : "API tests");
        AllureApi.AddFeature(featureTitle);
        AllureApi.AddStory(scenarioTitle);
        AllureApi.AddTags(tags.ToArray());
        AllureApi.SetOwner("QA Automation");
        AllureApi.SetSeverity(tags.Contains("smoke") ? SeverityLevel.critical : SeverityLevel.normal);

        AllureApi.SetDescription($"""
        Feature: {featureTitle}
        Scenario: {scenarioTitle}
        Tags: {string.Join(", ", tags.Select(tag => "@" + tag))}
        """);
    }
}
