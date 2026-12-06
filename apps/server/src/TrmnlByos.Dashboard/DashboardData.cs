// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Dashboard;

/// <summary>
/// The one input every card reads: the dashboard library. Each source in the server fills one
/// member. A null member means its source isn't set up or didn't answer, and the card says so
/// instead of drawing made-up numbers.
/// </summary>
public sealed record DashboardData(
    DateTimeOffset FetchedAt,
    IReadOnlyDictionary<string, MetricSeries> Metrics,
    WeatherInfo? Weather,
    HomeState? Home,
    VisitorNote? Note,
    PackStats? Pack,
    IReadOnlyList<ScoreRow>? WeeklyScores,
    IReadOnlyList<ServiceStatus>? Services,
    CountdownInfo? Countdown,
    IReadOnlyDictionary<string, WeatherInfo> Places)
{
    /// <summary>Data with every source missing.</summary>
    public static DashboardData Empty(DateTimeOffset fetchedAt) =>
        new(fetchedAt, new Dictionary<string, MetricSeries>(), null, null, null, null, null, null, null, new Dictionary<string, WeatherInfo>());
}

/// <summary>Who the image is for and when. Shown in the header bar.</summary>
public sealed record RenderContext(string DeviceName, DateTimeOffset Now, TimeZoneInfo Zone, double? BatteryVolts, int? WifiRssi)
{
    /// <summary>Today, in the dashboard's time zone.</summary>
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Now, Zone).DateTime);
}

/// <summary>How bars group readings.</summary>
public enum BucketSize
{
    /// <summary>One bar per local day.</summary>
    Day,

    /// <summary>One bar per ISO week, Monday to Sunday.</summary>
    Week,
}

/// <summary>A tracked number: its latest value, its last 24 hours, and its bars.</summary>
/// <param name="Current">Latest value, in minutes when <paramref name="IsDuration"/> is true.</param>
public sealed record MetricSeries(
    string Id,
    string Label,
    double? Current,
    bool IsDuration,
    string? Unit,
    IReadOnlyList<double> Trend,
    IReadOnlyList<MetricBucket> Buckets,
    BucketSize BucketSize,
    string Aggregate);

/// <summary>One bar. <see cref="double.NaN"/> means no readings in that period.</summary>
public sealed record MetricBucket(DateOnly Start, double Value);

/// <summary>Current conditions and the daily forecast, in the units the source used.</summary>
public sealed record WeatherInfo(
    string Condition,
    string Location,
    double? Temperature,
    double? High,
    double? Low,
    string Unit,
    IReadOnlyList<ForecastDay> Forecast);

/// <summary>
/// A date to count down to, such as the first day of a trip. The card works out the days left
/// from <see cref="RenderContext.Today"/>, so the numbers change at midnight even between fetches.
/// </summary>
/// <param name="Start">When the wait began, for the progress bar. Null hides the bar.</param>
public sealed record CountdownInfo(string Title, DateOnly Date, DateOnly? Start);

/// <summary>Where a countdown stands on one day. See <see cref="DashboardMath.Countdown"/>.</summary>
/// <param name="Days">Days to go: 0 on the day itself, negative after it.</param>
/// <param name="Progress">The share of the wait that has passed, 0 to 1, or null without a start date.</param>
/// <param name="Milestone">The next milestone at or below <paramref name="Days"/>, or null when none is left.</param>
public sealed record CountdownState(int Days, double? Progress, int? Milestone)
{
    /// <summary>Days until <see cref="Milestone"/>; 0 means it is today.</summary>
    public int? DaysToMilestone => Days - Milestone;
}

/// <summary>One forecast day.</summary>
public sealed record ForecastDay(DateOnly Day, string Condition, double? High, double? Low, double? Precipitation);

/// <summary>Home state: sensor rows and the last activity on one entity.</summary>
public sealed record HomeState(IReadOnlyList<SensorReading> Sensors, ActivityInfo? Activity);

/// <summary>One sensor row, already formatted.</summary>
public sealed record SensorReading(string Label, string Value, string Icon);

/// <summary>When something last changed, such as the front door.</summary>
public sealed record ActivityInfo(string Label, DateTimeOffset LastChanged);

/// <summary>A short message pushed to the dashboard, such as a doorbell compliment.</summary>
public sealed record VisitorNote(string Text, string? Title, DateTimeOffset ReceivedAt);

/// <summary>Counts from immich-dog-tagger.</summary>
public sealed record PackStats(int Detected, int Identified, IReadOnlyList<PetCount> TopPets);

/// <summary>One named pet and its photo count.</summary>
public sealed record PetCount(string Name, string Species, int Photos);

/// <summary>One Floppy Schnauzer score.</summary>
public sealed record ScoreRow(string Name, int Score);

/// <summary>One health check result.</summary>
public sealed record ServiceStatus(string Name, bool IsUp, int? LatencyMs);
