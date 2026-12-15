using System.IO;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Threading;
using GcpIntegration.Core.Auth;
using Microsoft.Extensions.Logging;

namespace GcpIntegration.Core.Rest;

public class GcpRestDownloadService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly OAuthTokenProvider _tokenProvider;
    private readonly ILogger<GcpRestDownloadService> _logger;

    public GcpRestDownloadService(
        IHttpClientFactory httpFactory,
        OAuthTokenProvider tokenProvider,
        ILogger<GcpRestDownloadService> logger)
    {
        _httpFactory = httpFactory;
        _tokenProvider = tokenProvider;
        _logger = logger;
    }

    /// <summary>
    /// Downloads a resource from a RESTful URL using an OAuth 2.0 bearer token.
    /// For GCS the URL should be:
    /// https://storage.googleapis.com/storage/v1/b/{bucket}/o/{object}?alt=media
    /// </summary>
    public async Task DownloadAsync(
        string url, string destinationPath, CancellationToken cancellationToken)
    {
        var token = await _tokenProvider.GetAccessTokenAsync(cancellationToken);

        var http = _httpFactory.CreateClient("GcpRest");
        http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await http.GetAsync(
            url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var directory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        await using var fileStream = File.Create(destinationPath);
        await response.Content.CopyToAsync(fileStream, cancellationToken);

        _logger.LogInformation(
            "Downloaded {Url} to {Path}", url, destinationPath);
    }
}