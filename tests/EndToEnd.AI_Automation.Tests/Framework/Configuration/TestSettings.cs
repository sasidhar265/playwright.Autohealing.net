namespace EndToEnd.AI_Automation.Tests.Framework.Configuration;

/// <summary>
/// Root configuration object for UI, API, and healing settings.
/// </summary>
public sealed class TestSettings
{
    /// <summary>
    /// Gets browser automation settings.
    /// </summary>
    public UiSettings Ui { get; init; } = new();

    /// <summary>
    /// Gets API automation settings.
    /// </summary>
    public ApiSettings Api { get; init; } = new();

    /// <summary>
    /// Gets locator healing settings.
    /// </summary>
    public HealingSettings Healing { get; init; } = new();
}

/// <summary>
/// Configuration values used by Playwright browser tests.
/// </summary>
public sealed class UiSettings
{
    /// <summary>Gets the base URL used by browser contexts.</summary>
    public string BaseUrl { get; init; } = "https://www.saucedemo.com";

    /// <summary>Gets the browser engine name: chromium, firefox, or webkit.</summary>
    public string Browser { get; init; } = "chromium";

    /// <summary>Gets whether the browser runs headlessly.</summary>
    public bool Headless { get; init; } = true;

    /// <summary>Gets the default Playwright timeout in milliseconds.</summary>
    public int TimeoutMs { get; init; } = 30000;

    /// <summary>Gets whether Playwright tracing is enabled.</summary>
    public bool Trace { get; init; } = true;

    /// <summary>Gets whether browser video recording is enabled.</summary>
    public bool Video { get; init; }
}

/// <summary>
/// Configuration values used by API tests.
/// </summary>
public sealed class ApiSettings
{
    /// <summary>Gets the base URL used by HttpClient.</summary>
    public string BaseUrl { get; init; } = "https://jsonplaceholder.typicode.com";

    /// <summary>Gets the HttpClient timeout in milliseconds.</summary>
    public int TimeoutMs { get; init; } = 30000;
}

/// <summary>
/// Configuration values used by deterministic locator healing.
/// </summary>
public sealed class HealingSettings
{
    /// <summary>Gets whether fallback locators may be used.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>Gets the relative path for persisted healing event JSON lines.</summary>
    public string OutputPath { get; init; } = "TestResults/healing/healing-events.jsonl";
}
