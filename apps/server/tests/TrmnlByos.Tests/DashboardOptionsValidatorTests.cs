// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using TrmnlByos.Dashboard;

namespace TrmnlByos.Tests;

[TestClass]
public class DashboardOptionsValidatorTests
{
    [TestMethod]
    public void Problems_DefaultOptions_AreValid()
    {
        Assert.AreEqual(0, DashboardOptionsValidator.Problems(new DashboardOptions()).Count);
    }

    [TestMethod]
    public void Problems_HomeAssistantWithoutToken_FailsFast()
    {
        var options = new DashboardOptions { HomeAssistant = new HomeAssistantOptions { BaseUrl = "http://homeassistant:8123" } };

        var problems = DashboardOptionsValidator.Problems(options);

        Assert.IsTrue(problems.Any(p => p.Contains("Token", StringComparison.Ordinal)), string.Join("\n", problems));
    }

    [TestMethod]
    public void Problems_UnknownLayoutAndCard_AreReported()
    {
        var options = new DashboardOptions
        {
            Devices = [new DashboardDevice { Id = "AA", Layout = "kitchen" }],
            Layouts = [new LayoutOptions { Id = "mine", Slots = [new SlotOptions { Card = "clock", X = 0, Y = 40, Width = 100, Height = 100 }] }],
        };

        var problems = DashboardOptionsValidator.Problems(options);

        Assert.IsTrue(problems.Any(p => p.Contains("\"kitchen\"", StringComparison.Ordinal)));
        Assert.IsTrue(problems.Any(p => p.Contains("\"clock\"", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void Problems_BadMetrics_AreReported()
    {
        var options = new DashboardOptions
        {
            Metrics =
            [
                new MetricOptions { Id = "Commute Time", Aggregate = "median", Bucket = "month", Buckets = 0 },
                new MetricOptions { Id = "steps", Entity = "sensor.steps" },
            ],
        };

        var problems = DashboardOptionsValidator.Problems(options);

        Assert.AreEqual(5, problems.Count, string.Join("\n", problems));
    }

    [TestMethod]
    public void Problems_BadWeatherPlaces_AreReported()
    {
        var options = new DashboardOptions
        {
            Weather = new WeatherOptions
            {
                Places =
                [
                    new WeatherPlaceOptions { Id = "orlando", Latitude = 28.42, Longitude = -81.58 },
                    new WeatherPlaceOptions { Id = "orlando", Latitude = 28.42, Longitude = -81.58 },
                    new WeatherPlaceOptions { Id = "Paris", Latitude = 48.86, Longitude = 2.35 },
                    new WeatherPlaceOptions { Id = "tokyo", Latitude = 35.68 },
                ],
            },
            Layouts =
            [
                new LayoutOptions
                {
                    Id = "trip",
                    Slots =
                    [
                        new SlotOptions { Card = "weather", Option = "orlando", X = 10, Y = 44, Width = 300, Height = 230 },
                        new SlotOptions { Card = "weather", Option = "lisbon", X = 320, Y = 44, Width = 300, Height = 230 },
                    ],
                },
            ],
        };

        var problems = DashboardOptionsValidator.Problems(options);

        Assert.AreEqual(4, problems.Count, string.Join("\n", problems));
        Assert.IsTrue(problems.Any(p => p.Contains("\"orlando\" is listed twice", StringComparison.Ordinal)));
        Assert.IsTrue(problems.Any(p => p.Contains("\"Paris\"", StringComparison.Ordinal)));
        Assert.IsTrue(problems.Any(p => p.Contains("\"tokyo\" needs a Latitude", StringComparison.Ordinal)));
        Assert.IsTrue(problems.Any(p => p.Contains("\"lisbon\"", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void Problems_CountdownWithoutHomeAssistant_IsReported()
    {
        var options = new DashboardOptions { Countdown = new CountdownOptions { Entity = "input_datetime.trip_start" } };

        var problems = DashboardOptionsValidator.Problems(options);

        Assert.AreEqual(1, problems.Count, string.Join("\n", problems));
        StringAssert.Contains(problems[0], "Dashboard:Countdown:Entity");
    }

    [TestMethod]
    public void Problems_HalfAWeatherLocation_IsReported()
    {
        var options = new DashboardOptions { Weather = new WeatherOptions { Latitude = 49.3 } };

        Assert.AreEqual(1, DashboardOptionsValidator.Problems(options).Count);
    }
}
