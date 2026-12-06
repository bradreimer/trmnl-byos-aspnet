namespace TrmnlByos.Dashboard;

/// <summary>Sample data for previews and tests. Set <c>Dashboard:Demo</c> to <c>true</c> to use it.</summary>
public static class DemoData
{
    public static DashboardSnapshot Create(DateTimeOffset now, TimeZoneInfo zone)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        double[] daily = [57.2, 58.1, 62.4, 66.0, 88.5, 58.3, 61.0];
        double[] trend =
        [
            4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27,
            27.5, 28, 28.6, 29.1, 28.4, 29.6, 30.4, 29.2, 30.9, 31.8, 30.6, 32.4, 31.9, 33.1, 32.0, 32.7,
        ];

        return new DashboardSnapshot(
            FetchedAt: now,
            Hero: new HeroMetric(
                Label: "EA",
                Value: 32.7,
                IsDuration: true,
                Unit: "min",
                Trend: trend,
                Daily: daily.Select((v, i) => new DailyValue(today.AddDays(i - daily.Length + 1), v)).ToList(),
                Aggregate: "max"),
            Weather: new WeatherInfo(
                Condition: "cloudy",
                Location: "Home",
                Temperature: 7.5,
                High: 7.5,
                Low: 4.5,
                Unit: "°C",
                Forecast:
                [
                    new(today.AddDays(1), "cloudy", 8, 3, 0),
                    new(today.AddDays(2), "rainy", 9, 5, 4.2),
                    new(today.AddDays(3), "cloudy", 7, 4, 0),
                    new(today.AddDays(4), "partlycloudy", 10, 4, 0),
                    new(today.AddDays(5), "rainy", 8, 5, 6.1),
                ]),
            Sensors:
            [
                new("Indoor", "21.4 °C", "thermometer"),
                new("Indoor humidity", "41%", "droplet"),
                new("Outdoor", "6.9 °C", "thermometer"),
            ],
            Activity: new ActivityInfo("Front door", now.AddMinutes(-58)),
            Note: new VisitorNote("That scarf is a whole mood. Great choice!", "Doorbell", now.AddMinutes(-58)),
            Pack: new PackStats(
                Detected: 4812,
                Identified: 4390,
                TopPets:
                [
                    new("Hermann", "dog", 2140),
                    new("Rory", "cat", 1288),
                    new("Biscuit", "dog", 512),
                    new("Mochi", "cat", 301),
                    new("Pepper", "dog", 149),
                ]),
            WeeklyScores:
            [
                new("Brad", 41),
                new("Wendi", 37),
                new("Hermann", 12),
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
            ]
        );
    }
}
