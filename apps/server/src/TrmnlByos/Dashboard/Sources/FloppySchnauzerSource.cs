// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Net.Http.Json;
using System.Text.Json;

namespace TrmnlByos.Dashboard.Sources;

/// <summary>Fills <see cref="DashboardData.WeeklyScores"/> with this week's top three from Floppy Schnauzer.</summary>
public sealed class FloppySchnauzerSource(IHttpClientFactory httpClientFactory) : IDashboardSource
{
    public string Name => "floppy schnauzer";

    public bool IsEnabled(DashboardOptions options) => !string.IsNullOrWhiteSpace(options.FloppySchnauzerUrl);

    public async Task<Func<DashboardData, DashboardData>> FetchAsync(SourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        using var client = httpClientFactory.CreateClient(DashboardService.HttpClientName);
        var top = await client.GetFromJsonAsync<JsonElement>(new Uri($"{context.Options.FloppySchnauzerUrl!.TrimEnd('/')}/api/scores/top"), cancellationToken).ConfigureAwait(false);
        IReadOnlyList<ScoreRow> rows = top.TryGetProperty("week", out var week)
            ? week.EnumerateArray().Select(e => new ScoreRow(e.GetProperty("name").GetString() ?? "?", e.GetProperty("score").GetInt32())).Take(3).ToList()
            : [];
        return data => data with { WeeklyScores = rows };
    }
}
