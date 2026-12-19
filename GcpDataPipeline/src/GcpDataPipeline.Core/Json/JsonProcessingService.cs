using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Threading;
using GcpDataPipeline.Core.Configuration;
using GcpDataPipeline.Core.Json.Models;
using GcpDataPipeline.Core.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GcpDataPipeline.Core.Json;

/// <summary>
/// Reads a JSON file from GCS, deserializes it, validates each record,
/// and returns the valid records plus a list of rejects.
/// </summary>
public class JsonProcessingService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private readonly GcsStorageService _storage;
    private readonly JsonProcessingOptions _options;
    private readonly ILogger<JsonProcessingService> _logger;

    public JsonProcessingService(
        GcsStorageService storage,
        IOptions<JsonProcessingOptions> options,
        ILogger<JsonProcessingService> logger)
    {
        _storage = storage;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<JsonProcessingResult> ProcessAsync(
        CancellationToken cancellationToken)
    {
        await using var stream = await _storage.OpenReadStreamAsync(
            _options.SourceBucket, _options.SourceObject, cancellationToken);

        var result = _options.IsNdjson
            ? await ReadNdjsonAsync(stream, cancellationToken)
            : await ReadSingleDocumentAsync(stream, cancellationToken);

        _logger.LogInformation(
            "Processed {Valid} valid / {Rejected} rejected records.",
            result.Valid.Count, result.Rejected.Count);

        return result;
    }

    // ---------- NDJSON: one JSON object per line ----------
    private async Task<JsonProcessingResult> ReadNdjsonAsync(
        Stream stream, CancellationToken cancellationToken)
    {
        var result = new JsonProcessingResult();

        // DeserializeAsyncEnumerable streams objects one at a time —
        // good for very large files and avoids loading everything in memory.
        var records = JsonSerializer.DeserializeAsyncEnumerable<OrderRecord>(
            stream, SerializerOptions, cancellationToken);

        await foreach (var record in records.WithCancellation(cancellationToken))
        {
            if (record is null) continue;

            var errors = Validate(record);
            if (errors.Count > 0)
            {
                result.Rejected.Add(new RejectedRecord(record, errors));
            }
            else
            {
                result.Valid.Add(record);
            }
        }

        return result;
    }

    // ---------- Single JSON document: either one object or an array ----------
    private async Task<JsonProcessingResult> ReadSingleDocumentAsync(
        Stream stream, CancellationToken cancellationToken)
    {
        using var doc = await JsonDocument.ParseAsync(
            stream, cancellationToken: cancellationToken);

        var result = new JsonProcessingResult();

        IEnumerable<JsonElement> elements = doc.RootElement.ValueKind switch
        {
            JsonValueKind.Array => doc.RootElement.EnumerateArray(),
            JsonValueKind.Object => new[] { doc.RootElement },
            _ => throw new JsonValidationException(
                new[] { $"Root element must be an object or array, found {doc.RootElement.ValueKind}." })
        };

        foreach (var element in elements)
        {
            OrderRecord? record;
            try
            {
                record = element.Deserialize<OrderRecord>(SerializerOptions);
            }
            catch (JsonException ex)
            {
                result.Rejected.Add(new RejectedRecord(null, new[] { ex.Message }));
                continue;
            }

            if (record is null) continue;

            var errors = Validate(record);
            if (errors.Count > 0)
                result.Rejected.Add(new RejectedRecord(record, errors));
            else
                result.Valid.Add(record);
        }

        return result;
    }

    private static List<string> Validate(OrderRecord record)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(
            record, new ValidationContext(record), results, validateAllProperties: true);

        return results.Select(r => r.ErrorMessage ?? "Unknown validation error").ToList();
    }
}

public class JsonProcessingResult
{
    public List<OrderRecord> Valid { get; } = new();
    public List<RejectedRecord> Rejected { get; } = new();
}

public record RejectedRecord(OrderRecord? Record, IReadOnlyList<string> Errors);