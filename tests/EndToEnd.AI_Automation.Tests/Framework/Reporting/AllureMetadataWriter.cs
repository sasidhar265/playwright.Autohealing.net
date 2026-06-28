using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EndToEnd.AI_Automation.Tests.Framework.Configuration;

namespace EndToEnd.AI_Automation.Tests.Framework.Reporting;

/// <summary>
/// Writes Allure environment, executor, category, and trend files before report generation.
/// </summary>
public static class AllureMetadataWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Writes all metadata files Allure consumes from the results directory.
    /// </summary>
    public static void WriteMetadata(string resultsDirectory, string historyDirectory)
    {
        Directory.CreateDirectory(resultsDirectory);

        RestoreHistory(resultsDirectory, historyDirectory);
        WriteTrends(resultsDirectory);
        WriteEnvironment(resultsDirectory);
        WriteCategories(resultsDirectory);
        WriteExecutor(resultsDirectory);
    }

    /// <summary>
    /// Persists generated trend history so the next test run can display trends.
    /// </summary>
    public static void SaveHistory(string generatedReportDirectory, string historyDirectory)
    {
        var generatedHistoryDirectory = Path.Combine(generatedReportDirectory, "history");
        if (!Directory.Exists(generatedHistoryDirectory))
        {
            var resultsHistoryDirectory = Path.Combine(AppContext.BaseDirectory, "allure-results", "history");
            if (Directory.Exists(resultsHistoryDirectory))
            {
                if (Directory.Exists(historyDirectory))
                {
                    Directory.Delete(historyDirectory, recursive: true);
                }

                CopyDirectory(resultsHistoryDirectory, historyDirectory);
            }

            return;
        }

        if (Directory.Exists(historyDirectory))
        {
            Directory.Delete(historyDirectory, recursive: true);
        }

        CopyDirectory(generatedHistoryDirectory, historyDirectory);
    }

    /// <summary>
    /// Builds current-run trend files from Allure result JSON files.
    /// </summary>
    private static void WriteTrends(string resultsDirectory)
    {
        var historyDirectory = Path.Combine(resultsDirectory, "history");
        Directory.CreateDirectory(historyDirectory);

        var summary = ReadCurrentRunSummary(resultsDirectory);
        var buildOrder = GetNextBuildOrder(historyDirectory);
        var reportName = $"Run {buildOrder}";
        var reportUrl = GetEnvironmentValue("ALLURE_REPORT_URL");

        AppendTrend(
            Path.Combine(historyDirectory, "history-trend.json"),
            new TrendEntry
            {
                BuildOrder = buildOrder,
                ReportName = reportName,
                ReportUrl = reportUrl,
                Data = new Dictionary<string, long>
                {
                    ["failed"] = summary.Failed,
                    ["broken"] = summary.Broken,
                    ["skipped"] = summary.Skipped,
                    ["passed"] = summary.Passed,
                    ["unknown"] = summary.Unknown,
                    ["total"] = summary.Total
                }
            });

        AppendTrend(
            Path.Combine(historyDirectory, "duration-trend.json"),
            new TrendEntry
            {
                BuildOrder = buildOrder,
                ReportName = reportName,
                ReportUrl = reportUrl,
                Data = new Dictionary<string, long>
                {
                    ["duration"] = summary.DurationSeconds
                }
            });

        AppendTrend(
            Path.Combine(historyDirectory, "retry-trend.json"),
            new TrendEntry
            {
                BuildOrder = buildOrder,
                ReportName = reportName,
                ReportUrl = reportUrl,
                Data = new Dictionary<string, long>
                {
                    ["run"] = summary.Total,
                    ["retry"] = 0
                }
            });

        AppendTrend(
            Path.Combine(historyDirectory, "categories-trend.json"),
            new TrendEntry
            {
                BuildOrder = buildOrder,
                ReportName = reportName,
                ReportUrl = reportUrl,
                Data = new Dictionary<string, long>
                {
                    ["Product defects"] = summary.Failed,
                    ["Test defects"] = summary.Broken
                }
            });
    }

    /// <summary>
    /// Reads current result files and aggregates status counts and duration.
    /// </summary>
    private static RunSummary ReadCurrentRunSummary(string resultsDirectory)
    {
        var summary = new RunSummary();

        foreach (var resultPath in Directory.EnumerateFiles(resultsDirectory, "*-result.json"))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(resultPath));
            var root = document.RootElement;
            var status = root.TryGetProperty("status", out var statusElement)
                ? statusElement.GetString()
                : null;

            switch (status)
            {
                case "passed":
                    summary.Passed++;
                    break;
                case "failed":
                    summary.Failed++;
                    break;
                case "broken":
                    summary.Broken++;
                    break;
                case "skipped":
                    summary.Skipped++;
                    break;
                default:
                    summary.Unknown++;
                    break;
            }

            if (root.TryGetProperty("start", out var startElement) &&
                root.TryGetProperty("stop", out var stopElement) &&
                startElement.TryGetInt64(out var start) &&
                stopElement.TryGetInt64(out var stop) &&
                stop > start)
            {
                summary.DurationMilliseconds += stop - start;
            }
        }

        return summary;
    }

    /// <summary>
    /// Calculates the next trend build order from existing history.
    /// </summary>
    private static int GetNextBuildOrder(string historyDirectory)
    {
        var historyTrendPath = Path.Combine(historyDirectory, "history-trend.json");
        if (!File.Exists(historyTrendPath))
        {
            return 1;
        }

        var entries = ReadTrend(historyTrendPath);
        return entries.Count == 0 ? 1 : entries.Max(entry => entry.BuildOrder) + 1;
    }

    /// <summary>
    /// Appends one trend point and caps the history length.
    /// </summary>
    private static void AppendTrend(string path, TrendEntry entry)
    {
        var entries = ReadTrend(path);
        entries.Add(entry);

        var latestEntries = entries
            .OrderBy(item => item.BuildOrder)
            .TakeLast(20)
            .ToArray();

        File.WriteAllText(path, JsonSerializer.Serialize(latestEntries, JsonOptions), Encoding.UTF8);
    }

    /// <summary>
    /// Reads an existing trend file and returns an empty list when it is missing or invalid.
    /// </summary>
    private static List<TrendEntry> ReadTrend(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<TrendEntry>>(File.ReadAllText(path), JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>
    /// Copies previously persisted history into the current Allure results directory.
    /// </summary>
    private static void RestoreHistory(string resultsDirectory, string historyDirectory)
    {
        if (!Directory.Exists(historyDirectory))
        {
            return;
        }

        var resultsHistoryDirectory = Path.Combine(resultsDirectory, "history");
        if (Directory.Exists(resultsHistoryDirectory))
        {
            Directory.Delete(resultsHistoryDirectory, recursive: true);
        }

        CopyDirectory(historyDirectory, resultsHistoryDirectory);
    }

    /// <summary>
    /// Writes environment.properties with runtime, browser, API, and framework details.
    /// </summary>
    private static void WriteEnvironment(string resultsDirectory)
    {
        var settings = AppSettings.Current;
        var environment = new SortedDictionary<string, string?>
        {
            ["Framework"] = "Reqnroll + NUnit",
            ["Runtime"] = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            ["OS"] = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
            ["Architecture"] = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
            ["Machine"] = Environment.MachineName,
            ["User"] = Environment.UserName,
            ["TestAssembly"] = Assembly.GetExecutingAssembly().GetName().Name,
            ["UI.BaseUrl"] = settings.Ui.BaseUrl,
            ["UI.Browser"] = settings.Ui.Browser,
            ["UI.Headless"] = settings.Ui.Headless.ToString(),
            ["UI.Trace"] = settings.Ui.Trace.ToString(),
            ["UI.Video"] = settings.Ui.Video.ToString(),
            ["API.BaseUrl"] = settings.Api.BaseUrl,
            ["Healing.Enabled"] = settings.Healing.Enabled.ToString(),
            ["Allure.ReportType"] = "single-file"
        };

        var content = string.Join(
            Environment.NewLine,
            environment.Select(item => $"{EscapeProperty(item.Key)}={EscapeProperty(item.Value ?? string.Empty)}"));

        File.WriteAllText(Path.Combine(resultsDirectory, "environment.properties"), content, Encoding.UTF8);
    }

    /// <summary>
    /// Writes defect categories used by Allure to group failed and broken tests.
    /// </summary>
    private static void WriteCategories(string resultsDirectory)
    {
        var categories = new[]
        {
            new AllureCategory
            {
                Name = "API or environment connectivity issue",
                MatchedStatuses = ["broken", "failed"],
                MessageRegex = ".*(HttpRequestException|SocketException|Connection refused|Name or service not known|No such host|SSL|TLS).*"
            },
            new AllureCategory
            {
                Name = "Timeout or flaky wait",
                MatchedStatuses = ["broken", "failed"],
                MessageRegex = ".*(Timeout|timed out|waiting for).*"
            },
            new AllureCategory
            {
                Name = "Locator or page object issue",
                MatchedStatuses = ["broken", "failed"],
                MessageRegex = ".*(Locator|selector|strict mode violation|element is not attached|ElementHandle).*"
            },
            new AllureCategory
            {
                Name = "Assertion or product behavior mismatch",
                MatchedStatuses = ["failed"],
                MessageRegex = ".*(Assert|Expected|But was|Multiple failures).*"
            },
            new AllureCategory
            {
                Name = "Test framework or hook issue",
                MatchedStatuses = ["broken"],
                TraceRegex = ".*(TestHooks|ObjectDisposedException|Reqnroll|NUnit).*"
            }
        };

        File.WriteAllText(
            Path.Combine(resultsDirectory, "categories.json"),
            JsonSerializer.Serialize(categories, JsonOptions),
            Encoding.UTF8);
    }

    /// <summary>
    /// Writes executor.json with local or CI run metadata.
    /// </summary>
    private static void WriteExecutor(string resultsDirectory)
    {
        var executor = new
        {
            name = GetEnvironmentValue("GITHUB_ACTIONS") == "true" ? "GitHub Actions" : "Local",
            type = GetEnvironmentValue("GITHUB_ACTIONS") == "true" ? "github" : "local",
            buildName = GetEnvironmentValue("GITHUB_RUN_NUMBER") ?? $"local-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}",
            buildUrl = GetGitHubRunUrl(),
            reportName = "End-to-End AI Automation Allure Report",
            reportUrl = GetEnvironmentValue("ALLURE_REPORT_URL")
        };

        File.WriteAllText(
            Path.Combine(resultsDirectory, "executor.json"),
            JsonSerializer.Serialize(executor, JsonOptions),
            Encoding.UTF8);
    }

    /// <summary>
    /// Builds a GitHub Actions run URL when the test executes in GitHub Actions.
    /// </summary>
    private static string? GetGitHubRunUrl()
    {
        var serverUrl = GetEnvironmentValue("GITHUB_SERVER_URL");
        var repository = GetEnvironmentValue("GITHUB_REPOSITORY");
        var runId = GetEnvironmentValue("GITHUB_RUN_ID");

        return string.IsNullOrWhiteSpace(serverUrl) ||
               string.IsNullOrWhiteSpace(repository) ||
               string.IsNullOrWhiteSpace(runId)
            ? null
            : $"{serverUrl}/{repository}/actions/runs/{runId}";
    }

    /// <summary>
    /// Reads an environment variable and normalizes blank values to null.
    /// </summary>
    private static string? GetEnvironmentValue(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    /// <summary>
    /// Recursively copies all files from one directory to another.
    /// </summary>
    private static void CopyDirectory(string sourceDirectory, string destinationDirectory)
    {
        Directory.CreateDirectory(destinationDirectory);

        foreach (var sourcePath in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories))
        {
            var relativePath = Path.GetRelativePath(sourceDirectory, sourcePath);
            var destinationPath = Path.Combine(destinationDirectory, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            File.Copy(sourcePath, destinationPath, overwrite: true);
        }
    }

    /// <summary>
    /// Escapes values using the Java properties file format expected by Allure.
    /// </summary>
    private static string EscapeProperty(string value)
    {
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace("=", "\\=", StringComparison.Ordinal)
            .Replace(":", "\\:", StringComparison.Ordinal);
    }
}

/// <summary>
/// Defect category model serialized to Allure categories.json.
/// </summary>
public sealed class AllureCategory
{
    public string Name { get; init; } = string.Empty;
    public string[] MatchedStatuses { get; init; } = [];
    public string? MessageRegex { get; init; }
    public string? TraceRegex { get; init; }
}

/// <summary>
/// Trend data point serialized to Allure history trend files.
/// </summary>
public sealed class TrendEntry
{
    public int BuildOrder { get; init; }
    public string ReportName { get; init; } = string.Empty;
    public string? ReportUrl { get; init; }
    public Dictionary<string, long> Data { get; init; } = [];
}

/// <summary>
/// Aggregated status and duration summary for one test run.
/// </summary>
public sealed class RunSummary
{
    public long Passed { get; set; }
    public long Failed { get; set; }
    public long Broken { get; set; }
    public long Skipped { get; set; }
    public long Unknown { get; set; }
    public long DurationMilliseconds { get; set; }
    public long Total => Passed + Failed + Broken + Skipped + Unknown;
    public long DurationSeconds => Math.Max(1, (long)Math.Ceiling(DurationMilliseconds / 1000d));
}
