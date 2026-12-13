using Confluent.Kafka;
using Microsoft.Extensions.Hosting;

public class KafkaConsumerService : BackgroundService
{
    private readonly IConsumer<string, string> _consumer;
    private readonly ILogger<KafkaConsumerService> _logger;
    private readonly string _topic;

    public KafkaConsumerService(
        IConfiguration config,
        ILogger<KafkaConsumerService> logger)
    {
        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"],
            GroupId = config["Kafka:GroupId"],
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false // manual commit
        };

        _consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
        _topic = config["Kafka:Topic"]!;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _consumer.Subscribe(_topic);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = _consumer.Consume(
                        TimeSpan.FromSeconds(1), stoppingToken);

                    if (result == null) continue;

                    _logger.LogInformation(
                        "Consumed from {Partition} at offset {Offset}: {Value}",
                        result.Partition, result.Offset, result.Message.Value);

                    // --- Process the message here ---

                    // Commit only after successful processing.
                    _consumer.Commit(result);
                }
                catch (OperationCanceledException)
                {
                    break; // graceful shutdown
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex,
                        "Consume error: {Reason}", ex.Error.Reason);
                    // Do NOT commit; message will be redelivered.
                }
            }
        }
        finally
        {
            _consumer.Close();
        }
    }

    public override void Dispose()
    {
        _consumer.Dispose();
        base.Dispose();
    }
}