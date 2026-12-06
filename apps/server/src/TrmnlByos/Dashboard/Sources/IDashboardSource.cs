// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Dashboard.Sources;

/// <summary>
/// One place dashboard data comes from. A source fetches its part and returns a change that fills
/// its member of <see cref="DashboardData"/>. Sources run in parallel; a source that throws
/// leaves its member null, and its cards say so. Sources are listed in
/// <see cref="DashboardServiceCollectionExtensions.AddDashboards"/>. See ADR-005.
/// </summary>
public interface IDashboardSource
{
    /// <summary>A short name for logs.</summary>
    string Name { get; }

    /// <summary>True when the settings turn this source on.</summary>
    bool IsEnabled(DashboardOptions options);

    /// <summary>Fetches this source's part and returns how to apply it.</summary>
    Task<Func<DashboardData, DashboardData>> FetchAsync(SourceContext context, CancellationToken cancellationToken);
}

/// <summary>What every source gets: the settings, the time, and the time zone.</summary>
public sealed record SourceContext(DashboardOptions Options, DateTimeOffset Now, TimeZoneInfo Zone)
{
    /// <summary>Today, in the dashboard's time zone.</summary>
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Now, Zone).DateTime);
}
