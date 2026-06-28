using EndToEnd.AI_Automation.Tests.Framework.Configuration;

namespace EndToEnd.AI_Automation.Tests.Framework.Api;

/// <summary>
/// Creates configured HTTP clients for API scenarios.
/// </summary>
public static class ApiClientFactory
{
    /// <summary>
    /// Creates an HttpClient with the configured base URL and timeout.
    /// </summary>
    public static HttpClient Create()
    {
        var settings = AppSettings.Current.Api;

        return new HttpClient
        {
            BaseAddress = new Uri(settings.BaseUrl),
            Timeout = TimeSpan.FromMilliseconds(settings.TimeoutMs)
        };
    }
}
