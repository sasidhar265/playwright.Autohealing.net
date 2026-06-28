using System.Net;

namespace EndToEnd.AI_Automation.Tests.Framework.Api;

/// <summary>
/// Holds the latest API request and response details for a scenario.
/// </summary>
public sealed class ApiScenarioContext
{
    /// <summary>Gets or sets the HTTP method used by the latest request.</summary>
    public string? Method { get; set; }

    /// <summary>Gets or sets the absolute URI used by the latest request.</summary>
    public Uri? RequestUri { get; set; }

    /// <summary>Gets or sets the status code returned by the latest response.</summary>
    public HttpStatusCode StatusCode { get; set; }

    /// <summary>Gets or sets the response body returned by the latest response.</summary>
    public string? Body { get; set; }

    /// <summary>Gets or sets the elapsed duration for the latest request.</summary>
    public TimeSpan Duration { get; set; }

    /// <summary>Gets or sets response and content headers from the latest response.</summary>
    public IDictionary<string, string[]> ResponseHeaders { get; set; } = new Dictionary<string, string[]>();
}
