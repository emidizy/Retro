using System.Security.Cryptography;
using System.Text;

namespace Retro.WebApi.Authorization;

public static class MetricsEndpointAuthorization
{
    public const string ApiKeyHeaderName = "X-Metrics-Key";

    public static bool IsEndpointEnabled(string? configuredApiKey, string environmentName)
        => !string.IsNullOrWhiteSpace(configuredApiKey) ||
           string.Equals(environmentName, Environments.Development, StringComparison.OrdinalIgnoreCase) ||
           string.Equals(environmentName, "Testing", StringComparison.OrdinalIgnoreCase);

    public static bool HasValidApiKey(HttpRequest request, string configuredApiKey)
    {
        var provided = request.Headers[ApiKeyHeaderName].ToString();
        if (string.IsNullOrEmpty(provided))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(provided),
            Encoding.UTF8.GetBytes(configuredApiKey));
    }
}
