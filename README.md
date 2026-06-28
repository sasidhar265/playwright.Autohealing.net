# End-to-End AI Automation Framework

Industry-style C# BDD automation framework for UI and API testing with Reqnroll, NUnit, Playwright .NET, Allure reporting, deterministic locator healing, failure root-cause analysis, and auto-fix suggestions.

## Stack

- C# / .NET 8
- Reqnroll + NUnit for BDD scenarios
- Playwright .NET for browser automation
- HttpClient for API automation
- Allure.Reqnroll plus Allure CLI for single-file HTML reporting
- Deterministic locator healing with JSONL event logging
- Failure diagnostics with root-cause and auto-fix attachments

## Project Structure

```text
tests/EndToEnd.AI_Automation.Tests
├── Application
│   └── Pages                  Page objects and application-facing UI abstractions
├── Bdd
│   ├── Hooks                  Reqnroll lifecycle hooks, DI setup, evidence collection
│   └── Steps                  Step definitions mapped to feature files
├── Features                   Gherkin feature files
├── Framework
│   ├── Api                    API client factory and scenario response context
│   ├── Browser                Playwright driver and browser evidence capture
│   ├── Configuration          Strongly typed settings loaded from JSON/env vars
│   ├── Diagnostics            Failure classification, RCA, and auto-fix suggestions
│   ├── Healing                Locator definitions, fallback healing, healing events
│   └── Reporting              Allure attachments, metadata, trends, report generation
├── appsettings.json           Default framework settings
├── allureConfig.json          Allure adapter settings
└── reqnroll.json              Reqnroll plugin/runtime settings
```

## Run Locally

Restore and build:

```bash
dotnet restore
dotnet build EndToEnd.AI_Automation.sln
```

Install Playwright browsers:

```bash
pwsh tests/EndToEnd.AI_Automation.Tests/bin/Debug/net8.0/playwright.ps1 install chromium
```

If PowerShell is not installed, invoke Playwright's bundled CLI directly:

```bash
~/.nuget/packages/microsoft.playwright/1.61.0/.playwright/node/darwin-arm64/node ~/.nuget/packages/microsoft.playwright/1.61.0/.playwright/package/cli.js install chromium
```

Run all tests:

```bash
dotnet test EndToEnd.AI_Automation.sln
```

Run by tag:

```bash
dotnet test EndToEnd.AI_Automation.sln --filter "Category=ui"
dotnet test EndToEnd.AI_Automation.sln --filter "Category=api"
dotnet test EndToEnd.AI_Automation.sln --filter "Category=smoke"
```

The `@intentional_failure` API scenario intentionally fails to demonstrate failure diagnostics and auto-fix suggestions:

```bash
dotnet test EndToEnd.AI_Automation.sln --filter "Category=intentional_failure"
```

## Configuration

Defaults live in `tests/EndToEnd.AI_Automation.Tests/appsettings.json`.

CI and local runs can override settings with environment variables using the `E2E_` prefix:

```bash
E2E_Ui__Headless=true
E2E_Ui__Browser=chromium
E2E_Api__BaseUrl=https://jsonplaceholder.typicode.com
```

Important settings:

- `Ui.BaseUrl`: browser application URL
- `Ui.Browser`: `chromium`, `firefox`, or `webkit`
- `Ui.Trace`: enables Playwright trace capture
- `Api.BaseUrl`: API service URL
- `Healing.Enabled`: allows fallback locators when the primary locator is missing
- `Healing.OutputPath`: JSONL healing event output path under the test output directory

## Reporting

Raw Allure results are written to:

```text
tests/EndToEnd.AI_Automation.Tests/bin/Debug/net8.0/allure-results
```

After each test run, the framework generates a single-file report:

```text
tests/EndToEnd.AI_Automation.Tests/bin/Debug/net8.0/allure-report.html
```

The report includes:

- scenario labels, tags, suite, story, owner, and severity
- masked UI login parameters
- API request/response attachments
- Playwright traces and failure screenshots for UI scenarios
- `environment.properties`
- `executor.json`
- `categories.json`
- trend files under `history`
- `Root cause analysis` text and JSON attachments for failures
- `Auto fix suggestion` text and JSON attachments for failures

Trend history is preserved between runs in:

```text
tests/EndToEnd.AI_Automation.Tests/bin/Debug/net8.0/.allure-history
```

## Failure Analysis

`Framework/Diagnostics/FailureAnalyzer.cs` classifies failures into practical categories:

- API or environment connectivity issue
- Timeout or flaky wait
- Locator or page object issue
- Product, data, or assertion issue

For each failure, the framework attaches:

- likely root cause
- captured runtime evidence
- recommended next checks
- suggested auto-fix
- validation command
- full exception details

The intentional API failure expects HTTP `201` while the API returns HTTP `200`. The generated auto-fix suggestion points to the exact feature-file line to update.

## Locator Healing

`Framework/Healing/LocatorHealer.cs` resolves a primary locator first, then tries configured fallback locators when healing is enabled.

Healing behavior:

- primary locator is always attempted first
- fallback locators are deterministic and ordered
- successful healing events are written as JSON lines
- healing is visible in test output
- no selector is silently changed in source code

## Class And Method Documentation

Core framework files include XML documentation comments describing each public method and the main private helper methods. The comments explain what each method does, what data it owns, and how it participates in the framework lifecycle.

Key classes:

- `AppSettings`: loads typed settings from JSON and environment variables
- `PlaywrightDriver`: owns browser lifecycle, page access, screenshot capture, and trace capture
- `ApiClientFactory`: creates configured API clients
- `ApiScenarioContext`: stores latest API request/response details
- `TestHooks`: registers services, collects evidence, generates reports, disposes resources
- `AllureMetadataWriter`: writes environment, executor, categories, and trend metadata
- `AllureReportGenerator`: invokes Allure CLI and persists the single-file report
- `FailureAnalyzer`: creates root-cause and auto-fix report models
- `LocatorHealer`: resolves primary and fallback locators
- `LoginPage`: page object for UI login behavior
- `ApiPostSteps` and `UiLoginSteps`: BDD bindings for API and UI scenarios

## Extension Points

- Add page objects under `Application/Pages`
- Add Reqnroll steps under `Bdd/Steps`
- Add hooks under `Bdd/Hooks`
- Add shared API clients or contexts under `Framework/Api`
- Add browser utilities under `Framework/Browser`
- Add reporting enrichments under `Framework/Reporting`
- Add diagnostic rules under `Framework/Diagnostics`
- Add locator healing models or strategies under `Framework/Healing`
