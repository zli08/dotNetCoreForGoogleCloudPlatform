using Confluent.Kafka;
using Confluent.Kafka.Admin;

public class KafkaTopicInitializer : IHostedService
{
    private readonly ILogger<KafkaTopicInitializer> _logger;
    private readonly string _bootstrapServers;

    public KafkaTopicInitializer(
        IConfiguration config,
        ILogger<KafkaTopicInitializer> logger)
    {
        _bootstrapServers = config["Kafka:BootstrapServers"]!;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var adminConfig = new AdminClientConfig
        {
            BootstrapServers = _bootstrapServers
        };

        using var adminClient = new AdminClientBuilder(adminConfig).Build();

        var topicSpecs = new[]
        {
            new TopicSpecification
            {
                Name = "orders",
                NumPartitions = 3,
                ReplicationFactor = 1 // use 3 in production
            },
            new TopicSpecification
            {
                Name = "user-updates",
                NumPartitions = 1,
                ReplicationFactor = 1
            }
        };

        try
        {
            await adminClient.CreateTopicsAsync(topicSpecs);
            _logger.LogInformation("Kafka topics created.");
        }
        catch (CreateTopicsException ex)
            when (ex.Results.All(r => r.Error.Code == ErrorCode.TopicAlreadyExists))
        {
            _logger.LogWarning("Topics already exist. Skipping creation.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}