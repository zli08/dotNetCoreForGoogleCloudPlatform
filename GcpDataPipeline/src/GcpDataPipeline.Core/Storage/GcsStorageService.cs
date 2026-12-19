using Google.Cloud.Storage.V1;
using GcpDataPipeline.Core.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Threading;

namespace GcpDataPipeline.Core.Storage;

/// <summary>
/// Wraps the GCS Storage client. Uses Application Default Credentials
/// (or the service-account file configured via GOOGLE_APPLICATION_CREDENTIALS).
/// </summary>
public class GcsStorageService
{
    private readonly StorageClient _storage;
    private readonly GcpOptions _gcpOptions;
    private readonly ILogger<GcsStorageService> _logger;

    public GcsStorageService(
        StorageClient storage,
        IOptions<GcpOptions> gcpOptions,
        ILogger<GcsStorageService> logger)
    {
        _storage = storage;
        _gcpOptions = gcpOptions.Value;
        _logger = logger;
    }

    /// <summary>
    /// Opens a read stream for the object. The caller is responsible for
    /// disposing the returned stream.
    /// </summary>
    public async Task<Stream> OpenReadStreamAsync(
        string bucket, string objectName, CancellationToken cancellationToken)
    {
        var ms = new MemoryStream();

        await _storage.DownloadObjectAsync(
            bucket,
            objectName,
            ms,
            cancellationToken: cancellationToken);

        ms.Position = 0;

        _logger.LogInformation(
            "Downloaded gs://{Bucket}/{Object} ({Bytes} bytes) into memory stream.",
            bucket, objectName, ms.Length);

        return ms;
    }

    /// <summary>
    /// Uploads a stream to a GCS object.
    /// </summary>
    public async Task UploadAsync(
        string bucket, string objectName, Stream content,
        string contentType, CancellationToken cancellationToken)
    {
        await _storage.UploadObjectAsync(
            bucket,
            objectName,
            contentType,
            content,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "Uploaded to gs://{Bucket}/{Object}.", bucket, objectName);
    }

    /// <summary>
    /// Returns true if the object exists in the bucket.
    /// </summary>
    public async Task<bool> ExistsAsync(
        string bucket, string objectName, CancellationToken cancellationToken)
    {
        try
        {
            await _storage.GetObjectAsync(
                bucket, objectName, cancellationToken: cancellationToken);
            return true;
        }
        catch (Google.GoogleApiException ex)
            when (ex.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    /// <summary>
    /// Lists object names under a given prefix (e.g. "incoming/").
    /// </summary>
    public async Task<IReadOnlyList<string>> ListAsync(
        string bucket, string prefix, CancellationToken cancellationToken)
    {
        var names = new List<string>();

        var objects = _storage.ListObjectsAsync(
            bucket, prefix);

        await foreach (var obj in objects.WithCancellation(cancellationToken))
        {
            if (!string.IsNullOrEmpty(obj.Name))
                names.Add(obj.Name);
        }

        _logger.LogInformation(
            "Listed {Count} objects under gs://{Bucket}/{Prefix}.",
            names.Count, bucket, prefix);

        return names;
    }
}