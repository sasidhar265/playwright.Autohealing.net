using System.Text.Json;
using EndToEnd.AI_Automation.Tests.Framework.Configuration;
using Microsoft.Playwright;
using Reqnroll;

namespace EndToEnd.AI_Automation.Tests.Framework.Healing;

/// <summary>
/// Resolves page locators with deterministic fallback healing and records healing events.
/// </summary>
public sealed class LocatorHealer
{
    private readonly ScenarioContext _scenarioContext;
    private readonly TestSettings _settings = AppSettings.Current;

    /// <summary>
    /// Creates a locator healer scoped to the current Reqnroll scenario.
    /// </summary>
    public LocatorHealer(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    /// <summary>
    /// Resolves the first available locator from the primary selector or configured fallback selectors.
    /// </summary>
    public async Task<ILocator> ResolveAsync(IPage page, LocatorDefinition definition)
    {
        var primary = page.Locator(definition.Primary);
        if (await primary.CountAsync() > 0)
        {
            return primary.First;
        }

        if (!_settings.Healing.Enabled)
        {
            return primary;
        }

        foreach (var fallback in definition.Fallbacks)
        {
            var candidate = page.Locator(fallback);
            if (await candidate.CountAsync() == 0)
            {
                continue;
            }

            var healingEvent = new HealingEvent(
                _scenarioContext.ScenarioInfo.Title,
                definition.Name,
                definition.Primary,
                fallback,
                0.85,
                DateTimeOffset.UtcNow);

            await PersistHealingEventAsync(healingEvent);
            TestContext.WriteLine($"Healed locator '{definition.Name}' from '{definition.Primary}' to '{fallback}'.");
            return candidate.First;
        }

        return primary;
    }

    /// <summary>
    /// Persists a healing event as one JSON line under the configured TestResults path.
    /// </summary>
    private async Task PersistHealingEventAsync(HealingEvent healingEvent)
    {
        var path = Path.Combine(AppContext.BaseDirectory, _settings.Healing.OutputPath);
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(healingEvent);
        await File.AppendAllTextAsync(path, json + Environment.NewLine);
    }
}
