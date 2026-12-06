// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Diagnostics;

namespace TrmnlByos.Dashboard.Sources;

/// <summary>Fills <see cref="DashboardData.Services"/>: each URL is up when it answers 2xx within 3 seconds.</summary>
public sealed class ServiceChecksSource(IHttpClientFactory httpClientFactory) : IDashboardSource
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(3);

    public string Name => "service checks";

    public bool IsEnabled(DashboardOptions options) => options.Services.Count > 0;

    public async Task<Func<DashboardData, DashboardData>> FetchAsync(SourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        using var client = httpClientFactory.CreateClient(DashboardService.HttpClientName);
        var results = await Task.WhenAll(context.Options.Services.Select(check => CheckAsync(client, check, cancellationToken))).ConfigureAwait(false);
        return data => data with { Services = results };
    }

    private static async Task<ServiceStatus> CheckAsync(HttpClient client, ServiceCheck check, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(s_timeout);
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var response = await client.GetAsync(new Uri(check.Url), HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
            return new ServiceStatus(check.Name, response.IsSuccessStatusCode, (int)stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new ServiceStatus(check.Name, false, null);
        }
    }
}
