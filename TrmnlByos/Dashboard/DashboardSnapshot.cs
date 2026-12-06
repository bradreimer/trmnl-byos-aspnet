namespace TrmnlByos.Dashboard;

/// <summary>Everything a layout can draw. Any part is null or empty when its source is not set up or not reachable.</summary>
public sealed record DashboardSnapshot(
    DateTimeOffset FetchedAt,
    HeroMetric? Hero,
    WeatherInfo? Weather,
    IReadOnlyList<SensorReading> Sensors,
    ActivityInfo? Activity,
    VisitorNote? Note,
    PackStats? Pack,
    IReadOnlyList<ScoreRow> WeeklyScores,
    IReadOnlyList<ServiceStatus> Services
);

/// <summary>The hero number, its recent trend and its daily totals.</summary>
/// <param name="Value">Current value, in minutes for durations.</param>
public sealed record HeroMetric(
    string Label,
    double Value,
    bool IsDuration,
    string? Unit,
    IReadOnlyList<double> Trend,
    IReadOnlyList<DailyValue> Daily,
    string Aggregate
);

public sealed record DailyValue(DateOnly Day, double Value);

public sealed record WeatherInfo(
    string Condition,
    string Location,
    double? Temperature,
    double? High,
    double? Low,
    string Unit,
    IReadOnlyList<ForecastDay> Forecast
);

public sealed record ForecastDay(DateOnly Day, string Condition, double? High, double? Low, double? Precipitation);

public sealed record SensorReading(string Label, string Value, string Icon);

public sealed record ActivityInfo(string Label, DateTimeOffset LastChanged);

/// <summary>A short message pushed to the dashboard, such as a doorbell compliment.</summary>
public sealed record VisitorNote(string Text, string? Title, DateTimeOffset ReceivedAt);

public sealed record PackStats(int Detected, int Identified, IReadOnlyList<PetCount> TopPets);

public sealed record PetCount(string Name, string Species, int Photos);

public sealed record ScoreRow(string Name, int Score);

public sealed record ServiceStatus(string Name, bool IsUp, int? LatencyMs);
