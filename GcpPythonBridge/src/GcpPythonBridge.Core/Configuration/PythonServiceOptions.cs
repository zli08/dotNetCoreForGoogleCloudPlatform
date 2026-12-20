namespace GcpPythonBridge.Core.Configuration;

public class PythonServiceOptions
{
    public const string SectionName = "PythonService";

    /// <summary>
    /// Full URL of the private Cloud Run service or Cloud Function,
    /// e.g. https://python-processor-xxxxx-uc.a.run.app
    /// </summary>
    public string ServiceUrl { get; set; } = string.Empty;

    /// <summary>
    /// Audience used when minting the ID token. For Cloud Run and Cloud
    /// Functions this must exactly equal the service URL.
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Optional path appended to ServiceUrl, e.g. "/process".
    /// Leave empty if the root path is the handler.
    /// </summary>
    public string EndpointPath { get; set; } = string.Empty;

    /// <summary>Request timeout in seconds.</summary>
    public int TimeoutSeconds { get; set; } = 100;
}