using Google.Apis.Auth.OAuth2;
using GcpPythonBridge.Core.Configuration;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;
using System.Threading;

namespace GcpPythonBridge.Core.Auth;

/// <summary>
/// Mints Google-signed ID tokens for invoking private Cloud Run services
/// and Cloud Functions. The audience must match the target service URL.
/// </summary>
public class IdTokenProvider
{
    private readonly GoogleCredential _credential;

    public IdTokenProvider(IOptions<GcpOptions> options)
    {
        var opts = options.Value;

        _credential = string.IsNullOrWhiteSpace(opts.ServiceAccountKeyPath)
            ? GoogleCredential.GetApplicationDefault()
            : GoogleCredential.FromFile(opts.ServiceAccountKeyPath);
    }

    public async Task<string> GetIdTokenAsync(
        string audience, CancellationToken cancellationToken = default)
    {
        var scoped = _credential.CreateScoped(
            "https://www.googleapis.com/auth/cloud-platform");

        // GetAccessTokenForRequestAsync with an authUri returns an ID
        // token whose `aud` claim is set to that URI.
        return await ((ITokenAccessWithHeaders)scoped.UnderlyingCredential)
            .GetAccessTokenForRequestAsync(
                authUri: audience,
                cancellationToken: cancellationToken);
    }
}