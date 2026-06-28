using System.Diagnostics;

namespace EndToEnd.AI_Automation.Tests.Framework.Reporting;

/// <summary>
/// Generates the single-file Allure HTML report after the test run completes.
/// </summary>
public static class AllureReportGenerator
{
    /// <summary>
    /// Writes Allure metadata, runs the Allure CLI, copies index.html to allure-report.html, and saves trend history.
    /// </summary>
    public static async Task GenerateSingleFileReportAsync()
    {
        var outputDirectory = AppContext.BaseDirectory;
        var resultsDirectory = Path.Combine(outputDirectory, "allure-results");
        var workingDirectory = Path.Combine(outputDirectory, ".allure-report");
        var historyDirectory = Path.Combine(outputDirectory, ".allure-history");
        var reportPath = Path.Combine(outputDirectory, "allure-report.html");

        if (!Directory.Exists(resultsDirectory))
        {
            Console.WriteLine($"Allure results directory was not found: {resultsDirectory}");
            return;
        }

        if (Directory.Exists(workingDirectory))
        {
            Directory.Delete(workingDirectory, recursive: true);
        }

        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "allure",
                Arguments = $"generate \"{resultsDirectory}\" --single-file -c -o \"{workingDirectory}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            }
        };

        try
        {
            AllureMetadataWriter.WriteMetadata(resultsDirectory, historyDirectory);

            process.Start();

            var standardOutput = await process.StandardOutput.ReadToEndAsync();
            var standardError = await process.StandardError.ReadToEndAsync();

            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                Console.WriteLine($"Allure report generation failed with exit code {process.ExitCode}.");
                Console.WriteLine(standardOutput);
                Console.WriteLine(standardError);
                return;
            }

            var generatedIndex = Path.Combine(workingDirectory, "index.html");
            if (!File.Exists(generatedIndex))
            {
                Console.WriteLine($"Allure generated output was missing: {generatedIndex}");
                return;
            }

            AllureMetadataWriter.SaveHistory(workingDirectory, historyDirectory);
            File.Copy(generatedIndex, reportPath, overwrite: true);
            Console.WriteLine($"Allure single-file report generated at {reportPath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Allure report generation failed: {ex}");
        }
        finally
        {
            if (Directory.Exists(workingDirectory))
            {
                Directory.Delete(workingDirectory, recursive: true);
            }
        }
    }
}
