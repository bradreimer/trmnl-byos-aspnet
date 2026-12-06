// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using TrmnlByos.Metrics;

namespace TrmnlByos.Dashboard.Sources;

/// <summary>
/// Fills <see cref="DashboardData.Metrics"/> from the server's own history. A metric with a Home
/// Assistant entity is sampled first, so its history grows while the dashboard runs. See
/// docs/specs/metric-history.md.
/// </summary>
public sealed class MetricsSource(MetricStore store, HomeAssistantClient homeAssistant, ILogger<MetricsSource> logger) : IDashboardSource
{
    // A sample equal to the last one is skipped unless the last one is this old. Keeps the file small.
    private static readonly TimeSpan s_repeatInterval = TimeSpan.FromMinutes(30);

    public string Name => "metrics";

    public bool IsEnabled(DashboardOptions options) => options.Metrics.Count > 0;

    public async Task<Func<DashboardData, DashboardData>> FetchAsync(SourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var series = new Dictionary<string, MetricSeries>(StringComparer.Ordinal);
        foreach (var metric in context.Options.Metrics)
        {
            if (!string.IsNullOrWhiteSpace(metric.Entity))
            {
                await SampleAsync(context, metric, cancellationToken).ConfigureAwait(false);
            }

            series[metric.Id] = Build(metric, store, context);
        }

        return data => data with { Metrics = series };
    }

    /// <summary>Turns stored readings into the series the cards draw. Pure apart from reading the store.</summary>
    public static MetricSeries Build(MetricOptions metric, MetricStore store, SourceContext context)
    {
        ArgumentNullException.ThrowIfNull(metric);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(context);
        var (isDuration, factor) = UnitScale(metric.Unit);
        var size = metric.BucketSize;
        var firstDay = DashboardMath.BucketStart(context.Today, size).AddDays(-(size == BucketSize.Week ? 7 : 1) * (metric.Buckets - 1));
        var since = new DateTimeOffset(firstDay.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).AddDays(-1);
        var readings = store.Read(metric.Id, since);

        var buckets = DashboardMath.Bucket(readings.Select(r => (r.At, r.Value * factor)), context.Zone, context.Today, size, metric.Buckets, metric.Aggregate);
        var trend = readings.Where(r => r.At >= context.Now.AddHours(-24)).Select(r => r.Value * factor).ToList();
        var latest = store.Latest(metric.Id);

        return new MetricSeries(
            Id: metric.Id,
            Label: string.IsNullOrWhiteSpace(metric.Label) ? metric.Id : metric.Label,
            Current: latest is null ? null : latest.Value * factor,
            IsDuration: isDuration,
            Unit: isDuration ? "min" : string.IsNullOrWhiteSpace(metric.Unit) ? null : metric.Unit,
            Trend: DashboardMath.Downsample(trend, 96),
            Buckets: buckets,
            BucketSize: size,
            Aggregate: metric.Aggregate);
    }

    /// <summary>Durations are stored in their own unit and drawn in minutes.</summary>
    public static (bool IsDuration, double Factor) UnitScale(string unit) =>
        unit.Trim().ToLowerInvariant() switch
        {
            "s" or "sec" or "seconds" => (true, 1.0 / 60),
            "min" or "minutes" => (true, 1.0),
            "h" or "hours" => (true, 60.0),
            _ => (false, 1.0),
        };

    private async Task SampleAsync(SourceContext context, MetricOptions metric, CancellationToken cancellationToken)
    {
        try
        {
            var state = await homeAssistant.GetStateAsync(context.Options.HomeAssistant, metric.Entity!, cancellationToken).ConfigureAwait(false);
            if (HomeAssistantClient.NumericState(state) is not { } value)
            {
                return;
            }

            var last = store.Latest(metric.Id);
            if (last is not null && last.Value.Equals(value) && context.Now - last.At < s_repeatInterval)
            {
                return;
            }

            store.Append(metric.Id, context.Now, value);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or KeyNotFoundException)
        {
            // The history still draws; only this sample is missing.
            logger.LogWarning("Dashboard: could not sample {Entity} for metric {Metric}: {Message}", metric.Entity, metric.Id, ex.Message);
        }
    }
}
