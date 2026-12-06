// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Dashboard;

/// <summary>Sample data for previews, screenshots, and tests. Set <c>Dashboard:Demo</c> to <c>true</c> to use it.</summary>
public static class DemoData
{
    /// <summary>The ID of the sample metric.</summary>
    public const string MetricId = "commute";

    /// <summary>The ID of the sample weather place.</summary>
    public const string PlaceId = "away";

    /// <summary>Builds the sample data, with dates relative to <paramref name="now"/>.</summary>
    public static DashboardData Create(DateTimeOffset now, TimeZoneInfo zone)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var thisWeek = DashboardMath.BucketStart(today, BucketSize.Week);
        double[] weekly = [57.2, 58.1, 62.4, 66.0, 88.5, 58.3, 61.0, 60.4, 61.9];
        double[] trend =
        [
            4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27,
            27.5, 28, 28.6, 29.1, 28.4, 29.6, 30.4, 29.2, 30.9, 31.8, 30.6, 32.4, 31.9, 33.1, 32.0, 32.7,
        ];

        var metric = new MetricSeries(
            Id: MetricId,
            Label: "Commute",
            Current: 32.7,
            IsDuration: true,
            Unit: "min",
            Trend: trend,
            Buckets: weekly.Select((v, i) => new MetricBucket(thisWeek.AddDays(7 * (i - weekly.Length + 1)), v)).ToList(),
            BucketSize: BucketSize.Week,
            Aggregate: "mean");

        return new DashboardData(
            FetchedAt: now,
            Metrics: new Dictionary<string, MetricSeries> { [MetricId] = metric },
            Weather: new WeatherInfo(
                Condition: "cloudy",
                Location: "Home",
                Temperature: 7.5,
                High: 7.5,
                Low: 4.5,
                Unit: "°C",
                Forecast:
                [
                    new(today, "cloudy", 7.5, 4.5, 0),
                    new(today.AddDays(1), "cloudy", 8, 3, 0),
                    new(today.AddDays(2), "rainy", 9, 5, 4.2),
                    new(today.AddDays(3), "cloudy", 7, 4, 0),
                    new(today.AddDays(4), "partlycloudy", 10, 4, 0),
                    new(today.AddDays(5), "rainy", 8, 5, 6.1),
                ]),
            Home: new HomeState(
                [
                    new("Indoor", "21.4 °C", "thermometer"),
                    new("Indoor humidity", "41%", "droplet"),
                    new("Outdoor", "6.9 °C", "thermometer"),
                ],
                new ActivityInfo("Front door", now.AddMinutes(-58))),
            Note: new VisitorNote("That scarf is a whole mood. Great choice!", "Doorbell", now.AddMinutes(-58)),
            Pack: new PackStats(
                Detected: 4812,
                Identified: 4390,
                TopPets:
                [
                    new("Maple", "dog", 2140),
                    new("Ziggy", "cat", 1288),
                    new("Biscuit", "dog", 512),
                    new("Mochi", "cat", 301),
                    new("Pepper", "dog", 149),
                ]),
            WeeklyScores:
            [
                new("Alex", 41),
                new("Sam", 37),
                new("Maple", 12),
            ],
            Services:
            [
                new("Immich", true, 18),
                new("Home Assistant", true, 9),
                new("Fibotrail", true, 22),
                new("Dog Tagger", true, 31),
                new("Floppy Schnauzer", true, 6),
                new("Doorbell compliments", false, null),
                new("Traefik", true, 4),
            ],
            Countdown: new CountdownInfo("The big trip", today.AddDays(100), today.AddDays(-26)),
            Places: new Dictionary<string, WeatherInfo>(StringComparer.OrdinalIgnoreCase)
            {
                [PlaceId] = new WeatherInfo(
                    Condition: "sunny",
                    Location: "Orlando",
                    Temperature: 24.5,
                    High: 26,
                    Low: 15,
                    Unit: "°C",
                    Forecast:
                    [
                        new(today, "sunny", 26, 15, 0),
                        new(today.AddDays(1), "partlycloudy", 27, 16, 0),
                        new(today.AddDays(2), "pouring", 25, 18, 12.4),
                        new(today.AddDays(3), "sunny", 24, 14, 0),
                        new(today.AddDays(4), "sunny", 25, 13, 0),
                        new(today.AddDays(5), "partlycloudy", 26, 15, 0),
                    ]),
            });
    }
}
