using GcpDataPipeline.Core.Configuration;
using GcpDataPipeline.Core.PubSub;
using GcpDataPipeline.Core.Rest;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;
using System.Threading;
using System;

namespace GcpDataPipeline.Worker;

public class PubSubWorker : BackgroundService
{
    private readonly PubSubPullService _pubSub;
    private readonly GcpRestDownloadService _download;
    private readonly GcpOptions _options;
    private readonly ILogger<PubSubWorker> _logger;

    public PubSubWorker(
        PubSubPullService pubSub,
        GcpRestDownloadService download,
        IOptions<GcpOptions> options,
        ILogger<PubSubWorker> logger)
    {
        _pubSub = pubSub;
        _download = download;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // 1. Pull messages from the Pub/Sub subscription.
                await _pubSub.PullOnceAsync(stoppingToken);

                // 2. Download from the configured RESTful endpoint.
                if (!string.IsNullOrWhiteSpace(_options.RestDownloadUrl))
                {
                    await _download.DownloadAsync(
                        _options.RestDownloadUrl,
                        _options.LocalDownloadPath,
                        stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Worker iteration failed.");
            }

            // Avoid a tight loop; adjust as needed.
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }
}