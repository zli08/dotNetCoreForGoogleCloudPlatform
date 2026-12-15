using Google.Apis.Auth.OAuth2;
using GcpIntegration.Core.Configuration;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;
using System.Threading;

namespace GcpIntegration.Core.Auth;

public class OAuthTokenProvider
{
    private readonly GoogleCredential _credential;
    private readonly string[] _scopes =
    {
        "https://www.googleapis.com/auth/cloud-platform"
    };

    public OAuthTokenProvider(IOptions<GcpOptions> options)
    {
        var opts = options.Value;

        _credential = string.IsNullOrWhiteSpace(opts.ServiceAccountKeyPath)
            ? GoogleCredential.GetApplicationDefault()
            : GoogleCredential.FromFile(opts.ServiceAccountKeyPath);

        _credential = _credential.CreateScoped(_scopes);
    }

    public async Task<string> GetAccessTokenAsync(
        CancellationToken cancellationToken = default)
    {
        return await _credential.UnderlyingCredential
            .GetAccessTokenForRequestAsync(cancellationToken: cancellationToken);
    }
}