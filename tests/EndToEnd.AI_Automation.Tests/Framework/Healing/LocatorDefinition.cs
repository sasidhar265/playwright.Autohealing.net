namespace EndToEnd.AI_Automation.Tests.Framework.Healing;

/// <summary>
/// Defines a primary locator and ordered fallback locators for a page element.
/// </summary>
public sealed record LocatorDefinition(
    string Name,
    string Primary,
    IReadOnlyCollection<string> Fallbacks);
