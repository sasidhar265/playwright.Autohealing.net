using EndToEnd.AI_Automation.Tests.Framework.Configuration;
using Microsoft.Playwright;

namespace EndToEnd.AI_Automation.Tests.Framework.Browser;

/// <summary>
/// Owns the Playwright process, browser, context, page, and evidence capture for UI scenarios.
/// </summary>
public sealed class PlaywrightDriver : IAsyncDisposable
{
    private readonly UiSettings _settings = AppSettings.Current.Ui;
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private IBrowserContext? _context;

    /// <summary>
    /// Gets the active Playwright page for the current UI scenario.
    /// </summary>
    public IPage Page { get; private set; } = null!;

    /// <summary>
    /// Starts Playwright, launches the configured browser, creates a context, and opens a page.
    /// </summary>
    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await GetBrowserType().LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = _settings.Headless
        });

        _context = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = _settings.BaseUrl,
            RecordVideoDir = _settings.Video ? "TestResults/videos" : null
        });

        _context.SetDefaultTimeout(_settings.TimeoutMs);

        if (_settings.Trace)
        {
            await _context.Tracing.StartAsync(new TracingStartOptions
            {
                Screenshots = true,
                Snapshots = true,
                Sources = true
            });
        }

        Page = await _context.NewPageAsync();
    }

    /// <summary>
    /// Captures a full-page screenshot for a failed scenario and returns the absolute file path.
    /// </summary>
    public async Task<string?> CaptureScreenshotAsync(string scenarioTitle)
    {
        if (Page is null)
        {
            return null;
        }

        var path = Path.Combine("TestResults", "screenshots", $"{SafeFileName(scenarioTitle)}.png");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await Page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = true });
        return Path.GetFullPath(path);
    }

    /// <summary>
    /// Stops Playwright tracing and returns the trace archive path when tracing is enabled.
    /// </summary>
    public async Task<string?> StopTraceAsync(string scenarioTitle)
    {
        if (_context is null || !_settings.Trace)
        {
            return null;
        }

        var path = Path.Combine("TestResults", "traces", $"{SafeFileName(scenarioTitle)}.zip");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await _context.Tracing.StopAsync(new TracingStopOptions { Path = path });
        return Path.GetFullPath(path);
    }

    /// <summary>
    /// Closes Playwright resources created for the scenario.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_context is not null)
        {
            await _context.CloseAsync();
        }

        if (_browser is not null)
        {
            await _browser.CloseAsync();
        }

        _playwright?.Dispose();
    }

    /// <summary>
    /// Resolves the configured browser name into a Playwright browser type.
    /// </summary>
    private IBrowserType GetBrowserType()
    {
        return _settings.Browser.ToLowerInvariant() switch
        {
            "firefox" => _playwright!.Firefox,
            "webkit" => _playwright!.Webkit,
            _ => _playwright!.Chromium
        };
    }

    /// <summary>
    /// Converts scenario names into filesystem-safe evidence file names.
    /// </summary>
    private static string SafeFileName(string value)
    {
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(invalidChar, '_');
        }

        return value.Replace(' ', '_');
    }
}
