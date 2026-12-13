using Confluent.Kafka;

public class KafkaProducerService
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaProducerService> _logger;

    public KafkaProducerService(
        IConfiguration config,
        ILogger<KafkaProducerService> logger)
    {
        var producerConfig = new ProducerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"]
        };

        _producer = new ProducerBuilder<string, string>(producerConfig).Build();
        _logger = logger;
    }

    public async Task ProduceAsync(
        string topic, string key, string value,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _producer.ProduceAsync(
                topic,
                new Message<string, string> { Key = key, Value = value },
                cancellationToken);

            _logger.LogInformation(
                "Delivered to {TopicPartitionOffset}",
                result.TopicPartitionOffset);
        }
        catch (ProduceException<string, string> ex)
        {
            _logger.LogError(ex,
                "Delivery failed: {Reason}", ex.Error.Reason);
        }
    }
}