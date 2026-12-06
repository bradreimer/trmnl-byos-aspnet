// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Net.Http.Json;

namespace TrmnlByos;

/// <summary>
/// The container's health check. The runtime image has no curl, so the server checks itself:
/// <c>TrmnlByos healthcheck</c> requests <c>/health</c> and exits 0 when the answer is ok.
/// </summary>
public static class HealthCheck
{
    /// <summary>The command-line argument that runs the health check instead of the server.</summary>
    public const string Command = "healthcheck";

    /// <summary>The version from the image: 0.2.0 for a release, edge-1a2b3c4 from main, dev otherwise.</summary>
    public static string Version => Environment.GetEnvironmentVariable("TRMNL_BYOS_VERSION") is { Length: > 0 } version ? version : "dev";

    /// <summary>Requests <c>/health</c>: 0 when it answers 200 with status "ok", else 1.</summary>
    public static async Task<int> RunAsync(HttpClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        try
        {
            using var response = await client.GetAsync(new Uri("/health", UriKind.Relative)).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return 1;
            }

            var body = await response.Content.ReadFromJsonAsync<HealthStatus>().ConfigureAwait(false);
            return body?.Status == "ok" ? 0 : 1;
        }
        catch (HttpRequestException)
        {
            return 1;
        }
        catch (TaskCanceledException)
        {
            return 1;
        }
    }

    /// <summary>Checks the server in this container on the port in <c>ASPNETCORE_HTTP_PORTS</c>, with a 5-second timeout.</summary>
    public static async Task<int> RunLocalAsync()
    {
        var port = Environment.GetEnvironmentVariable("ASPNETCORE_HTTP_PORTS")?.Split(';')[0] ?? "3000";
        using var client = new HttpClient { BaseAddress = new Uri($"http://localhost:{port}"), Timeout = TimeSpan.FromSeconds(5) };
        return await RunAsync(client).ConfigureAwait(false);
    }

    private sealed record HealthStatus(string Status);
}
