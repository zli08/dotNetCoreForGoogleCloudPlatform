using GcpPythonBridge.Core.Python;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using System;

namespace GcpPythonBridge.Worker;

public class PythonInvocationWorker : BackgroundService
{
    private readonly IPythonService _python;
    private readonly ILogger<PythonInvocationWorker> _logger;

    public PythonInvocationWorker(
        IPythonService python,
        ILogger<PythonInvocationWorker> logger)
    {
        _python = python;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var response = await _python.InvokeAsync(new PythonRequest
                {
                    Name = "GcpPythonBridge",
                    Payload = new Dictionary<string, object?>
                    {
                        ["source"] = "dotnet-worker",
                        ["timestamp"] = DateTimeOffset.UtcNow
                    }
                }, stoppingToken);

                _logger.LogInformation(
                    "Python replied: {Message}", response.Message);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Python invocation failed.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}