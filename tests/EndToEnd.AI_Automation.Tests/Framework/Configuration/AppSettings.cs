using Microsoft.Extensions.Configuration;

namespace EndToEnd.AI_Automation.Tests.Framework.Configuration;

/// <summary>
/// Loads strongly typed test settings from appsettings.json and E2E_* environment variables.
/// </summary>
public static class AppSettings
{
    private static readonly Lazy<TestSettings> LazySettings = new(Load);

    /// <summary>
    /// Gets the cached settings instance for the current test process.
    /// </summary>
    public static TestSettings Current => LazySettings.Value;

    /// <summary>
    /// Builds the configuration pipeline and binds it to the TestSettings model.
    /// </summary>
    private static TestSettings Load()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddEnvironmentVariables(prefix: "E2E_")
            .Build();

        return configuration.Get<TestSettings>() ?? new TestSettings();
    }
}
