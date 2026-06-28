using EndToEnd.AI_Automation.Tests.Framework.Healing;
using Microsoft.Playwright;

namespace EndToEnd.AI_Automation.Tests.Application.Pages;

/// <summary>
/// Page object for the Sauce Demo login page and login result assertions.
/// </summary>
public sealed class LoginPage
{
    private readonly IPage _page;
    private readonly LocatorHealer _healer;

    /// <summary>
    /// Creates a login page object using the active Playwright page and locator healer.
    /// </summary>
    public LoginPage(IPage page, LocatorHealer healer)
    {
        _page = page;
        _healer = healer;
    }

    /// <summary>
    /// Navigates to the configured application root URL.
    /// </summary>
    public async Task OpenAsync()
    {
        await _page.GotoAsync("/");
    }

    /// <summary>
    /// Enters credentials and submits the login form.
    /// </summary>
    public async Task LoginAsync(string username, string password)
    {
        var usernameInput = await _healer.ResolveAsync(_page, new LocatorDefinition(
            "Username input",
            "[data-test='username']",
            new[] { "#user-name", "input[name='user-name']", "input[placeholder='Username']" }));

        var passwordInput = await _healer.ResolveAsync(_page, new LocatorDefinition(
            "Password input",
            "[data-test='password']",
            new[] { "#password", "input[name='password']", "input[placeholder='Password']" }));

        var loginButton = await _healer.ResolveAsync(_page, new LocatorDefinition(
            "Login button",
            "[data-test='login-button']",
            new[] { "#login-button", "input[type='submit']" }));

        await usernameInput.FillAsync(username);
        await passwordInput.FillAsync(password);
        await loginButton.ClickAsync();
    }

    /// <summary>
    /// Asserts that the inventory products page is visible after login.
    /// </summary>
    public async Task AssertProductsPageAsync()
    {
        await Assertions.Expect(_page.Locator("[data-test='title']")).ToHaveTextAsync("Products");
    }

    /// <summary>
    /// Asserts that the login error banner contains the expected text.
    /// </summary>
    public async Task AssertErrorContainsAsync(string expectedText)
    {
        await Assertions.Expect(_page.Locator("[data-test='error']")).ToContainTextAsync(expectedText);
    }
}
