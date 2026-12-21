using System.Net;
using System.Security.Cryptography;
using System.Text;

using Microsoft.AspNetCore.Http;

namespace XperienceCommunity.Reporting.Mcp;

/// <summary>Lets a request through only when it comes from this machine, is addressed to it, and carries the secret.</summary>
/// <param name="secret">The secret.</param>
internal sealed class LocalRequestGuard(string secret)
{
    /// <summary>The authorization scheme, with the space that separates it from the secret.</summary>
    private const string Scheme = "Bearer ";

    /// <summary>The hash of the secret; hashes have one length, so a comparison doesn't reveal the secret's.</summary>
    private readonly byte[] secretHash = SHA256.HashData(Encoding.UTF8.GetBytes(secret));

    /// <summary>Checks a request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The status code to refuse it with and the reason, which holds nothing the request sent; null when it may go on.</returns>
    public (int StatusCode, string Reason)? FindProblem(HttpRequest request) =>

        // An unknown address is refused: only a known loopback address proves the request is local.
        request.HttpContext.Connection.RemoteIpAddress is not { } address || !IPAddress.IsLoopback(address)
            ? (StatusCodes.Status403Forbidden, "it doesn't come from this machine")

        // A web page can point its own domain name at this machine; the browser then sends that name as the host.
        : !IsLoopbackHost(request.Host.Host) ? (StatusCodes.Status403Forbidden, "its host name isn't localhost")
        : !HasSecret(request.Headers.Authorization.ToString()) ? (StatusCodes.Status401Unauthorized, "it doesn't carry the secret")
        : null;

    /// <summary>Tells whether a host name means this machine without asking DNS.</summary>
    /// <param name="host">The host name, without the port.</param>
    /// <returns>True for <c>localhost</c> and loopback IP addresses.</returns>
    private static bool IsLoopbackHost(string? host) =>
        string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));

    /// <summary>Compares the secret of an Authorization header in constant time.</summary>
    /// <param name="authorization">The header's value.</param>
    /// <returns>True when it holds the secret.</returns>
    private bool HasSecret(string authorization) =>
        authorization.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase)
        && CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(authorization[Scheme.Length..])), secretHash);
}
