namespace GcpPythonBridge.Core.Configuration;

public class GcpOptions
{
    public const string SectionName = "Gcp";

    public string ProjectId { get; set; } = string.Empty;

    /// <summary>
    /// Path to a service-account JSON key file. Leave empty to use
    /// Application Default Credentials (ADC): workload identity on GCP,
    /// or the GOOGLE_APPLICATION_CREDENTIALS env var locally.
    /// </summary>
    public string ServiceAccountKeyPath { get; set; } = string.Empty;
}