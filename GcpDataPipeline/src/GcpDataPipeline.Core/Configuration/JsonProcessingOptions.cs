namespace GcpDataPipeline.Core.Configuration;

public class JsonProcessingOptions
{
    public const string SectionName = "JsonProcessing";

    /// <summary>GCS bucket the input JSON file lives in.</summary>
    public string SourceBucket { get; set; } = string.Empty;

    /// <summary>
    /// Object name (path) inside the bucket, e.g.
    /// "incoming/orders-2024-01-01.json".
    /// </summary>
    public string SourceObject { get; set; } = string.Empty;

    /// <summary>
    /// True if the file is newline-delimited JSON (one object per line).
    /// False if it is a single JSON object or an array of objects.
    /// </summary>
    public bool IsNdjson { get; set; } = false;

    /// <summary>GCS bucket to write failed/rejected records to.</summary>
    public string ErrorBucket { get; set; } = string.Empty;

    /// <summary>BigQuery target, e.g. "my-project.warehouse.orders".</summary>
    public string BigQueryTable { get; set; } = string.Empty;

    /// <summary>Maximum records to insert per BigQuery batch.</summary>
    public int BatchSize { get; set; } = 500;
}