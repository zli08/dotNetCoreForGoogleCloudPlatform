using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Threading;
using GcpPythonBridge.Core.Auth;
using GcpPythonBridge.Core.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GcpPythonBridge.Core.Python;

/// <summary>
/// Calls a private Python Cloud Run service or Cloud Function over HTTP(S),
/// attaching an ID token whose audience matches the service URL.
/// </summary>
public class PythonService : IPythonService
{
    private readonly HttpClient _http;
    private readonly IdTokenProvider _tokenProvider;
    private readonly PythonServiceOptions _options;
    private readonly ILogger<PythonService> _logger;

    public PythonService(
        HttpClient http,
        IdTokenProvider tokenProvider,
        IOptions<PythonServiceOptions> options,
        ILogger<PythonService> logger)
    {
        _http = http;
        _tokenProvider = tokenProvider;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<PythonResponse> InvokeAsync(
        PythonRequest request, CancellationToken cancellationToken = default)
    {
        var audience = string.IsNullOrWhiteSpace(_options.Audience)
            ? _options.ServiceUrl
            : _options.Audience;

        var idToken = await _tokenProvider.GetIdTokenAsync(
            audience, cancellationToken);

        var url = BuildUrl();

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(new
            {
                name = request.Name,
                payload = request.Payload
            })
        };

        httpRequest.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", idToken);

        using var response = await _http.SendAsync(httpRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Python service returned {Status}: {Body}",
                (int)response.StatusCode, body);
            response.EnsureSuccessStatusCode();
        }

        var raw = JsonSerializer.Deserialize<Dictionary<string, object?>>(body)
                  ?? new Dictionary<string, object?>();

        var message = raw.TryGetValue("message", out var m)
            ? m?.ToString() ?? string.Empty
            : string.Empty;

        _logger.LogInformation("Python service replied: {Message}", message);

        return new PythonResponse { Message = message, Raw = raw };
    }

    private string BuildUrl()
    {
        var baseUrl = _options.ServiceUrl.TrimEnd('/');

        if (string.IsNullOrWhiteSpace(_options.EndpointPath))
            return baseUrl;

        var path = _options.EndpointPath.StartsWith("/")
            ? _options.EndpointPath
            : "/" + _options.EndpointPath;

        return baseUrl + path;
    }
}