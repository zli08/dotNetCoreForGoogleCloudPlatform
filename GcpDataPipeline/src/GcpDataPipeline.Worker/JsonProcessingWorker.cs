using GcpDataPipeline.Core.BigQuery;
using GcpDataPipeline.Core.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;
using System.Threading;
using System;

namespace GcpDataPipeline.Worker;

/// <summary>
/// Runs the JSON processing pipeline once at startup and then on a
/// fixed interval. For event-driven processing, replace the polling loop
/// with a Pub/Sub subscription on the GCS notification topic.
/// </summary>
public class JsonProcessingWorker : BackgroundService
{
    private readonly JsonProcessingService _processor;
    private readonly BigQueryWriterService _bqWriter;
    private readonly ILogger<JsonProcessingWorker> _logger;

    public JsonProcessingWorker(
        JsonProcessingService processor,
        BigQueryWriterService bqWriter,
        ILogger<JsonProcessingWorker> logger)
    {
        _processor = processor;
        _bqWriter = bqWriter;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = await _processor.ProcessAsync(stoppingToken);

                if (result.Rejected.Count > 0)
                {
                    _logger.LogWarning(
                        "Skipping {Count} invalid records. First errors: {Errors}",
                        result.Rejected.Count,
                        string.Join("; ", result.Rejected
                            .Take(5)
                            .Select(r => string.Join(", ", r.Errors))));
                }

                if (result.Valid.Count > 0)
                {
                    await _bqWriter.WriteAsync(result.Valid, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "JSON processing iteration failed.");
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }
}