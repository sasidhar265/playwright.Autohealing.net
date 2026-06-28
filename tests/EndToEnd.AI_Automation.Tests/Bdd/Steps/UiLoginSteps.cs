using Allure.Net.Commons;
using EndToEnd.AI_Automation.Tests.Application.Pages;
using EndToEnd.AI_Automation.Tests.Framework.Browser;
using EndToEnd.AI_Automation.Tests.Framework.Healing;
using Reqnroll;

namespace EndToEnd.AI_Automation.Tests.Bdd.Steps;

/// <summary>
/// Step definitions for browser login scenarios.
/// </summary>
[Binding]
public sealed class UiLoginSteps
{
    private readonly PlaywrightDriver _driver;
    private readonly LocatorHealer _healer;

    /// <summary>
    /// Creates UI login steps with the scenario browser driver and locator healer.
    /// </summary>
    public UiLoginSteps(PlaywrightDriver driver, LocatorHealer healer)
    {
        _driver = driver;
        _healer = healer;
    }

    /// <summary>
    /// Opens the application login page.
    /// </summary>
    [Given("I open the application")]
    public async Task GivenIOpenTheApplication()
    {
        await LoginPage().OpenAsync();
    }

    /// <summary>
    /// Logs in with the provided credentials and records masked credentials in Allure.
    /// </summary>
    [When("I log in with username {string} and password {string}")]
    public async Task WhenILogInWithUsernameAndPassword(string username, string password)
    {
        AllureApi.AddTestParameter("username", username);
        AllureApi.AddTestParameter("password", "***");

        await LoginPage().LoginAsync(username, password);
    }

    /// <summary>
    /// Verifies that a successful login reached the products page.
    /// </summary>
    [Then("I should see the products page")]
    public async Task ThenIShouldSeeTheProductsPage()
    {
        await LoginPage().AssertProductsPageAsync();
    }

    /// <summary>
    /// Verifies that the login page shows the expected validation error.
    /// </summary>
    [Then("I should see a login error containing {string}")]
    public async Task ThenIShouldSeeALoginErrorContaining(string expectedText)
    {
        await LoginPage().AssertErrorContainsAsync(expectedText);
    }

    /// <summary>
    /// Creates a page object for the current Playwright page.
    /// </summary>
    private LoginPage LoginPage() => new(_driver.Page, _healer);
}
