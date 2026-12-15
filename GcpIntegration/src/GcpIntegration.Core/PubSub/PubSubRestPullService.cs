using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Threading;
using GcpIntegration.Core.Auth;

public class PubSubRestPullService
{
	private readonly IHttpClientFactory _httpFactory;
	private readonly OAuthTokenProvider _tokenProvider;
	private readonly GcpOptions _options;
	private readonly ILogger<PubSubRestPullService> _logger;

	public PubSubRestPullService(
		IHttpClientFactory httpFactory,
		OAuthTokenProvider tokenProvider,
		IOptions<GcpOptions> options,
		ILogger<PubSubRestPullService> logger)
	{
		_httpFactory = httpFactory;
		_tokenProvider = tokenProvider;
		_options = options.Value;
		_logger = logger;
	}

	public async Task PullViaRestAsync(CancellationToken cancellationToken)
	{
		var token = await _tokenProvider.GetAccessTokenAsync(cancellationToken);
		var http = _httpFactory.CreateClient("GcpRest");
		http.DefaultRequestHeaders.Authorization =
			new AuthenticationHeaderValue("Bearer", token);

		var pullUrl =
			$"https://pubsub.googleapis.com/v1/projects/{_options.ProjectId}" +
			$"/subscriptions/{_options.SubscriptionId}:pull";

		var body = new { maxMessages = 10 };

		using var response = await http.PostAsJsonAsync(
			pullUrl, body, cancellationToken);
		response.EnsureSuccessStatusCode();

		var json = await response.Content.ReadAsStringAsync(cancellationToken);
		using var doc = JsonDocument.Parse(json);

		var ackIds = new List<string>();

		if (doc.RootElement.TryGetProperty("receivedMessages", out var messages))
		{
			foreach (var msg in messages.EnumerateArray())
			{
				var ackId = msg.GetProperty("ackId").GetString()!;
				var data = msg.GetProperty("message")
							  .GetProperty("data").GetString();

				_logger.LogInformation("REST pulled message data: {Data}", data);
				ackIds.Add(ackId);
			}
		}

		if (ackIds.Count > 0)
		{
			var ackUrl =
				$"https://pubsub.googleapis.com/v1/projects/{_options.ProjectId}" +
				$"/subscriptions/{_options.SubscriptionId}:acknowledge";

			using var ackResponse = await http.PostAsJsonAsync(
				ackUrl, new { ackIds }, cancellationToken);
			ackResponse.EnsureSuccessStatusCode();
		}
	}
}