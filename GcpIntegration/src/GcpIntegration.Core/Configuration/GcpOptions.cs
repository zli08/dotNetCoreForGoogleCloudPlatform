namespace GcpIntegration.Core.Configuration;

public class GcpOptions
{
    public const string SectionName = "Gcp";

    public string ProjectId { get; set; } = string.Empty;
    public string SubscriptionId { get; set; } = string.Empty;

    /// <summary>
    /// Path to a service-account JSON key. Leave empty to use
    /// Application Default Credentials (ADC).
    /// </summary>
    public string ServiceAccountKeyPath { get; set; } = string.Empty;

    /// <summary>
    /// RESTful URL to download from. For GCS use:
    /// https://storage.googleapis.com/storage/v1/b/{bucket}/o/{object}?alt=media
    /// </summary>
    public string RestDownloadUrl { get; set; } = string.Empty;

    public string LocalDownloadPath { get; set; } = string.Empty;
}