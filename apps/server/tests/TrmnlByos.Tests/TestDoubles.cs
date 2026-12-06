// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using TrmnlByos.Dashboard;

namespace TrmnlByos.Tests;

/// <summary>Answers requests from a table keyed by "METHOD path-prefix". Unknown paths get 404.</summary>
internal sealed class RouteHandler(Dictionary<string, (HttpStatusCode Status, string Body)> routes) : HttpMessageHandler
{
    public bool SawBearerToken { get; private set; }

    public List<Uri> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        if (request.Headers.Authorization is { Scheme: "Bearer", Parameter: "token" })
        {
            SawBearerToken = true;
        }

        var path = request.RequestUri!.AbsolutePath.TrimStart('/');
        var key = $"{request.Method} {Uri.UnescapeDataString(path)}";
        var match = routes.Keys.Where(k => key.StartsWith(k, StringComparison.Ordinal)).OrderByDescending(k => k.Length).FirstOrDefault();
        var (status, body) = match is null ? (HttpStatusCode.NotFound, "") : routes[match];
        return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
    }
}

internal sealed class SingleClientFactory(HttpMessageHandler handler) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
}

internal sealed class FixedOptionsMonitor(DashboardOptions value) : IOptionsMonitor<DashboardOptions>
{
    public DashboardOptions CurrentValue => value;

    public DashboardOptions Get(string? name) => value;

    public IDisposable? OnChange(Action<DashboardOptions, string?> listener) => null;
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
