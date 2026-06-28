namespace EndToEnd.AI_Automation.Tests.Framework.Healing;

/// <summary>
/// Represents one deterministic locator healing decision made during a scenario.
/// </summary>
public sealed record HealingEvent(
    string Scenario,
    string ElementName,
    string FailedLocator,
    string HealedLocator,
    double Confidence,
    DateTimeOffset CreatedAt);
