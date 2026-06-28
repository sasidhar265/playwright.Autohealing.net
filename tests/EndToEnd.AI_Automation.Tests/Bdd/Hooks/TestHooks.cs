using EndToEnd.AI_Automation.Tests.Framework.Api;
using EndToEnd.AI_Automation.Tests.Framework.Browser;
using EndToEnd.AI_Automation.Tests.Framework.Diagnostics;
using EndToEnd.AI_Automation.Tests.Framework.Healing;
using EndToEnd.AI_Automation.Tests.Framework.Reporting;
using NUnit.Framework.Interfaces;
using Reqnroll;
using Reqnroll.BoDi;

namespace EndToEnd.AI_Automation.Tests.Bdd.Hooks;

/// <summary>
/// Reqnroll hooks that configure per-scenario services, collect evidence, and generate Allure reports.
/// </summary>
[Binding]
public sealed class TestHooks
{
    private readonly IObjectContainer _container;
    private readonly FeatureContext _featureContext;
    private readonly ScenarioContext _scenarioContext;

    /// <summary>
    /// Creates hook bindings with access to Reqnroll DI, feature context, and scenario context.
    /// </summary>
    public TestHooks(IObjectContainer container, FeatureContext featureContext, ScenarioContext scenarioContext)
    {
        _container = container;
        _featureContext = featureContext;
        _scenarioContext = scenarioContext;
    }

    /// <summary>
    /// Registers scenario-scoped services and starts Playwright for UI scenarios.
    /// </summary>
    [BeforeScenario(Order = 0)]
    public async Task RegisterScenarioServicesAsync()
    {
        AllureReporting.AddScenarioMetadata(
            _featureContext.FeatureInfo.Title,
            _scenarioContext.ScenarioInfo.Title,
            _scenarioContext.ScenarioInfo.Tags);

        _container.RegisterInstanceAs(new LocatorHealer(_scenarioContext));
        _container.RegisterInstanceAs(new ApiScenarioContext());
        _container.RegisterInstanceAs(ApiClientFactory.Create());

        if (_scenarioContext.ScenarioInfo.Tags.Contains("ui"))
        {
            var driver = new PlaywrightDriver();
            await driver.InitializeAsync();
            _container.RegisterInstanceAs(driver);
        }
    }

    /// <summary>
    /// Generates the final single-file Allure report after all scenarios have completed.
    /// </summary>
    [AfterTestRun(Order = 10000)]
    public static Task GenerateAllureReportAsync()
    {
        return AllureReportGenerator.GenerateSingleFileReportAsync();
    }

    /// <summary>
    /// Collects root-cause evidence for failures and browser evidence for UI scenarios.
    /// </summary>
    [AfterScenario(Order = 0)]
    public async Task CollectEvidenceAsync()
    {
        if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed &&
            _scenarioContext.TestError is not null)
        {
            await AttachRootCauseAnalysisAsync();
        }

        if (_scenarioContext.ScenarioInfo.Tags.Contains("ui") &&
            _container.IsRegistered<PlaywrightDriver>())
        {
            await AttachPlaywrightEvidenceAsync();
        }
    }

    /// <summary>
    /// Builds and attaches root-cause and auto-fix reports for the scenario failure.
    /// </summary>
    private async Task AttachRootCauseAnalysisAsync()
    {
        var evidenceCaptureIssues = new List<string>();
        var currentUrl = default(string);
        var pageTitle = default(string);

        if (_container.IsRegistered<PlaywrightDriver>())
        {
            var driver = _container.Resolve<PlaywrightDriver>();
            try
            {
                currentUrl = driver.Page.Url;
                pageTitle = await driver.Page.TitleAsync();
            }
            catch (Exception ex)
            {
                evidenceCaptureIssues.Add($"Unable to read Playwright page state: {ex.Message}");
            }
        }

        var apiContext = _container.IsRegistered<ApiScenarioContext>()
            ? _container.Resolve<ApiScenarioContext>()
            : null;

        var rootCause = FailureAnalyzer.BuildRootCauseAnalysis(
            _scenarioContext.TestError!,
            _scenarioContext.ScenarioInfo.Title,
            _scenarioContext.ScenarioInfo.Tags,
            currentUrl,
            pageTitle,
            apiContext?.Method,
            apiContext?.RequestUri,
            apiContext is null ? null : (int)apiContext.StatusCode,
            apiContext?.Body);

        rootCause.Evidence.EvidenceCaptureIssues = evidenceCaptureIssues.ToArray();

        AllureReporting.AddTextAttachment("Root cause analysis", rootCause.ToText());
        AllureReporting.AddJsonAttachment("Root cause analysis structure", rootCause);
        AllureReporting.AddTextAttachment("Auto fix suggestion", rootCause.AutoFix.ToText());
        AllureReporting.AddJsonAttachment("Auto fix suggestion structure", rootCause.AutoFix);
        TestContext.WriteLine($"Failure classification: {rootCause.Classification.Category}");
        TestContext.WriteLine($"Auto fix suggestion: {rootCause.AutoFix.Summary}");
    }

    /// <summary>
    /// Captures UI failure screenshots and Playwright traces without masking the original failure.
    /// </summary>
    private async Task AttachPlaywrightEvidenceAsync()
    {
        var driver = _container.Resolve<PlaywrightDriver>();
        var title = _scenarioContext.ScenarioInfo.Title;

        if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
        {
            await TryAttachFileAsync(
                "Failure screenshot",
                "image/png",
                () => driver.CaptureScreenshotAsync(title));
        }

        await TryAttachFileAsync(
            "Playwright trace",
            "application/zip",
            () => driver.StopTraceAsync(title));
    }

    /// <summary>
    /// Runs an evidence capture callback and attaches the resulting file to NUnit and Allure.
    /// </summary>
    private static async Task TryAttachFileAsync(
        string name,
        string contentType,
        Func<Task<string?>> captureAsync)
    {
        try
        {
            var path = await captureAsync();
            if (path is null)
            {
                return;
            }

            TestContext.AddTestAttachment(path, name);
            AllureReporting.AddFileAttachment(name, path, contentType);
        }
        catch (Exception ex)
        {
            AllureReporting.AddTextAttachment($"{name} capture error", ex.ToString());
            TestContext.WriteLine($"{name} capture error: {ex}");
        }
    }

    /// <summary>
    /// Disposes scenario-scoped browser and HTTP resources.
    /// </summary>
    [AfterScenario(Order = 100)]
    public async Task DisposeScenarioServicesAsync()
    {
        if (_container.IsRegistered<PlaywrightDriver>())
        {
            await _container.Resolve<PlaywrightDriver>().DisposeAsync();
        }

        if (_container.IsRegistered<HttpClient>())
        {
            _container.Resolve<HttpClient>().Dispose();
        }
    }
}
