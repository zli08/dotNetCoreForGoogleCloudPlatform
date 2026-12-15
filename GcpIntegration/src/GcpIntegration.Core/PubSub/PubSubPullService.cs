using Google.Cloud.PubSub.V1;
using GcpIntegration.Core.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;
using System.Threading;

namespace GcpIntegration.Core.PubSub;

public class PubSubPullService
{
    private readonly GcpOptions _options;
    private readonly ILogger<PubSubPullService> _logger;

    public PubSubPullService(
        IOptions<GcpOptions> options,
        ILogger<PubSubPullService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task PullOnceAsync(CancellationToken cancellationToken)
    {
        // Create the client. In production, create it once and reuse it.
        var subscriber = await SubscriberServiceApiClient.CreateAsync(cancellationToken);

        var subscriptionName = SubscriptionName.FromProjectSubscription(
            _options.ProjectId, _options.SubscriptionId);

        // Pull up to 10 messages. The service may return fewer.
        var response = await subscriber.PullAsync(
            subscriptionName,
            maxMessages: 10,
            cancellationToken: cancellationToken);

        foreach (var received in response.ReceivedMessages)
        {
            var data = received.Message.Data.ToStringUtf8();
            _logger.LogInformation(
                "Received message {MessageId}: {Data}",
                received.Message.MessageId, data);

            // --- Process the message here ---

            // Acknowledge so it is not redelivered.
            await subscriber.AcknowledgeAsync(
                subscriptionName,
                new[] { received.AckId },
                cancellationToken);
        }

        _logger.LogInformation(
            "Pulled {Count} messages from {Subscription}",
            response.ReceivedMessages.Count, _options.SubscriptionId);
    }
}