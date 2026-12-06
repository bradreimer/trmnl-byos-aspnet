// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using TrmnlByos.Dashboard;
using TrmnlByos.Dashboard.Sources;
using TrmnlByos.Metrics;

namespace TrmnlByos.Tests;

[TestClass]
public class DashboardSourcesTests
{
    private static readonly DateTimeOffset s_now = new(2026, 12, 6, 18, 30, 0, TimeSpan.Zero); // A Sunday.

    // A response in the shape Open-Meteo documents for this request. The network in CI can't reach
    // the API, so this sample stands in for a recorded one.
    private const string OpenMeteoSample = """
        {
          "latitude": 49.28, "longitude": -123.12, "timezone": "America/Vancouver", "utc_offset_seconds": -28800,
          "current_units": { "time": "iso8601", "temperature_2m": "°C", "weather_code": "wmo code", "is_day": "" },
          "current": { "time": "2026-12-06T10:30", "interval": 900, "temperature_2m": 7.5, "weather_code": 3, "is_day": 1 },
          "daily_units": { "time": "iso8601", "weather_code": "wmo code", "temperature_2m_max": "°C", "temperature_2m_min": "°C", "precipitation_sum": "mm" },
          "daily": {
            "time": ["2026-12-06", "2026-12-07", "2026-12-08", "2026-12-09", "2026-12-10", "2026-12-11"],
            "weather_code": [3, 61, 65, 2, 0, 71],
            "temperature_2m_max": [7.5, 8.1, 9.0, 7.2, 10.4, 1.0],
            "temperature_2m_min": [4.5, 3.2, 5.1, 4.0, 4.4, -2.5],
            "precipitation_sum": [0.0, 4.2, 18.3, 0.1, 0.0, 6.1]
          }
        }
        """;

    private string m_metricsPath = null!;

    [TestInitialize]
    public void Initialize() => m_metricsPath = Path.Combine(Path.GetTempPath(), "trmnl-tests", Guid.NewGuid() + ".jsonl");

    [TestCleanup]
    public void Cleanup() => File.Delete(m_metricsPath);

    [TestMethod]
    public async Task Service_AllSources_FillEveryMember()
    {
        var handler = new RouteHandler(new Dictionary<string, (HttpStatusCode, string)>
        {
            ["GET ha/api/states/sensor.commute_time"] = (HttpStatusCode.OK, """{"state":"32.7","attributes":{"unit_of_measurement":"min"},"last_changed":"2026-12-06T18:00:00Z"}"""),
            ["GET ha/api/states/sensor.indoor_temperature"] = (HttpStatusCode.OK, """{"state":"21.44","attributes":{"unit_of_measurement":"°C"},"last_changed":"2026-12-06T18:00:00Z"}"""),
            ["GET ha/api/states/sensor.indoor_humidity"] = (HttpStatusCode.OK, """{"state":"41","attributes":{"unit_of_measurement":"%"},"last_changed":"2026-12-06T18:00:00Z"}"""),
            ["GET ha/api/states/binary_sensor.front_door"] = (HttpStatusCode.OK, """{"state":"off","attributes":{},"last_changed":"2026-12-06T17:32:00Z"}"""),
            ["GET v1/forecast"] = (HttpStatusCode.OK, OpenMeteoSample),
            ["GET tagger/metrics/pets-per-library"] = (HttpStatusCode.OK, """{"libraries":[{"library":"a","dogs_detected":10,"dogs_identified":8,"cats_detected":5,"cats_identified":4},{"library":"b","dogs_detected":1,"dogs_identified":1,"cats_detected":0,"cats_identified":0}]}"""),
            ["GET tagger/metrics/friends-in-frame"] = (HttpStatusCode.OK, """{"nodes":[{"id":1,"name":"Ziggy","species":"cat","image_count":4},{"id":2,"name":"Maple","species":"dog","image_count":9}],"edges":[]}"""),
            ["GET floppy/api/scores/top"] = (HttpStatusCode.OK, """{"week":[{"name":"Alex","score":41,"achievedAt":"2026-12-06T10:00:00Z"}],"year":[],"allTime":[]}"""),
            ["GET up/health"] = (HttpStatusCode.OK, "ok"),
            ["GET down/health"] = (HttpStatusCode.ServiceUnavailable, "no"),
        });

        var options = new DashboardOptions
        {
            TimeZone = "UTC",
            Metrics = [new MetricOptions { Id = "commute", Label = "Commute", Unit = "min", Entity = "sensor.commute_time", Bucket = "week", Buckets = 3, Aggregate = "max" }],
            Weather = new WeatherOptions { Latitude = 49.28, Longitude = -123.12, Name = "Home", BaseUrl = new Uri("http://test/") },
            HomeAssistant = new HomeAssistantOptions
            {
                BaseUrl = "http://test/ha",
                Token = "token",
                Sensors =
                [
                    new SensorOptions { Entity = "sensor.indoor_temperature", Label = "Indoor", Icon = "thermometer" },
                    new SensorOptions { Entity = "sensor.indoor_humidity", Label = "Humidity", Icon = "droplet" },
                ],
                ActivityEntity = "binary_sensor.front_door",
            },
            DogTaggerUrl = "http://test/tagger",
            FloppySchnauzerUrl = "http://test/floppy",
            Services =
            [
                new ServiceCheck { Name = "Up", Url = "http://test/up/health" },
                new ServiceCheck { Name = "Down", Url = "http://test/down/health" },
            ],
        };

        var store = NewStore();
        store.Append("commute", s_now.AddDays(-8), 10); // Last week (Monday, November 23 to Sunday, November 29).
        store.Append("commute", s_now.AddDays(-2), 25);
        var service = NewService(handler, options, store);

        var data = await service.GetDataAsync(CancellationToken.None);

        var commute = data.Metrics["commute"];
        Assert.AreEqual(32.7, commute.Current!.Value, 0.001, "the sampled value is the newest");
        Assert.IsTrue(commute.IsDuration);
        Assert.AreEqual(3, commute.Buckets.Count);
        Assert.IsTrue(double.IsNaN(commute.Buckets[0].Value), "no readings two weeks back");
        Assert.AreEqual(10, commute.Buckets[1].Value);
        Assert.AreEqual(32.7, commute.Buckets[2].Value, 0.001);
        Assert.AreEqual(3, store.Read("commute", DateTimeOffset.MinValue).Count, "the sample was saved");

        Assert.IsNotNull(data.Weather);
        Assert.AreEqual("cloudy", data.Weather.Condition);
        Assert.AreEqual(7.5, data.Weather.Temperature);
        Assert.AreEqual(6, data.Weather.Forecast.Count);

        Assert.IsNotNull(data.Home);
        Assert.AreEqual("21.4 °C", data.Home.Sensors[0].Value);
        Assert.AreEqual("41%", data.Home.Sensors[1].Value);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 6, 17, 32, 0, TimeSpan.Zero), data.Home.Activity!.LastChanged);

        Assert.IsNotNull(data.Pack);
        Assert.AreEqual(16, data.Pack.Detected);
        Assert.AreEqual(13, data.Pack.Identified);
        Assert.AreEqual("Maple", data.Pack.TopPets[0].Name);

        Assert.AreEqual(41, data.WeeklyScores!.Single().Score);

        Assert.AreEqual(2, data.Services!.Count);
        Assert.IsTrue(data.Services.Single(s => s.Name == "Up").IsUp);
        Assert.IsFalse(data.Services.Single(s => s.Name == "Down").IsUp);

        Assert.IsTrue(handler.SawBearerToken, "Home Assistant calls must send the token.");
    }

    [TestMethod]
    public async Task Service_FailingSource_LeavesOnlyItsMemberEmpty()
    {
        var handler = new RouteHandler(new Dictionary<string, (HttpStatusCode, string)>
        {
            ["GET floppy/api/scores/top"] = (HttpStatusCode.OK, """{"week":[{"name":"Sam","score":37}],"year":[],"allTime":[]}"""),
        });
        var options = new DashboardOptions
        {
            Weather = new WeatherOptions { Latitude = 1, Longitude = 2, BaseUrl = new Uri("http://test/") },
            DogTaggerUrl = "http://test/tagger",
            FloppySchnauzerUrl = "http://test/floppy",
        };

        var data = await NewService(handler, options, NewStore()).GetDataAsync(CancellationToken.None);

        Assert.IsNull(data.Weather);
        Assert.IsNull(data.Pack);
        Assert.IsNull(data.Home, "a source that isn't set up stays null");
        Assert.AreEqual("Sam", data.WeeklyScores!.Single().Name);
    }

    [TestMethod]
    public async Task Service_SameSample_IsNotSavedTwiceWithinHalfAnHour()
    {
        var handler = new RouteHandler(new Dictionary<string, (HttpStatusCode, string)>
        {
            ["GET ha/api/states/sensor.steps"] = (HttpStatusCode.OK, """{"state":"1200","attributes":{},"last_changed":"2026-12-06T18:00:00Z"}"""),
        });
        var options = new DashboardOptions
        {
            CacheSeconds = 0,
            HomeAssistant = new HomeAssistantOptions { BaseUrl = "http://test/ha", Token = "token" },
            Metrics = [new MetricOptions { Id = "steps", Entity = "sensor.steps" }],
        };
        var store = NewStore();
        var time = new FixedTimeProvider(s_now);
        var service = NewService(handler, options, store, time);

        await service.GetDataAsync(CancellationToken.None);
        time.Now = s_now.AddMinutes(10);
        await service.GetDataAsync(CancellationToken.None);
        time.Now = s_now.AddMinutes(45);
        await service.GetDataAsync(CancellationToken.None);

        Assert.AreEqual(2, store.Read("steps", DateTimeOffset.MinValue).Count);
    }

    [TestMethod]
    public async Task Service_CountdownAndPlaces_FillTheirMembers()
    {
        var handler = new RouteHandler(new Dictionary<string, (HttpStatusCode, string)>
        {
            ["GET ha/api/states/input_datetime.trip_start"] = (HttpStatusCode.OK, """{"state":"2027-03-15","attributes":{"has_date":true,"has_time":false}}"""),
            ["GET ha/api/states/input_datetime.countdown_start"] = (HttpStatusCode.OK, """{"state":"unknown","attributes":{}}"""),
            ["GET v1/forecast"] = (HttpStatusCode.OK, OpenMeteoSample),
        });
        var options = new DashboardOptions
        {
            HomeAssistant = new HomeAssistantOptions { BaseUrl = "http://test/ha", Token = "token" },
            Countdown = new CountdownOptions { Title = "Trip", Entity = "input_datetime.trip_start", StartEntity = "input_datetime.countdown_start" },
            Weather = new WeatherOptions
            {
                BaseUrl = new Uri("http://test/"),
                Places = [new WeatherPlaceOptions { Id = "orlando", Name = "Orlando", Latitude = 28.4195, Longitude = -81.5812 }],
            },
        };
        var service = NewService(handler, options, NewStore());

        var data = await service.GetDataAsync(CancellationToken.None);

        Assert.AreEqual(new CountdownInfo("Trip", new DateOnly(2027, 3, 15), null), data.Countdown, "a start that isn't a date hides the progress bar");
        Assert.IsNull(data.Weather, "the home location isn't set");
        Assert.AreEqual("Orlando", data.Places["ORLANDO"].Location, "place IDs ignore case");
        Assert.IsTrue(handler.Requests.Any(u => u.Query.Contains("latitude=28.4195&longitude=-81.5812", StringComparison.Ordinal)));
    }

    [TestMethod]
    [DataRow("2027-03-15", "2027-03-15")]
    [DataRow("2027-03-15 09:30:00", "2027-03-15")]
    [DataRow("unavailable", null)]
    [DataRow("15/03/2027", null)]
    public void Countdown_DateState_ReadsTheDatePart(string state, string? expected)
    {
        using var json = JsonDocument.Parse($$"""{"state":"{{state}}"}""");

        Assert.AreEqual(expected is null ? null : DateOnly.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), CountdownSource.DateState(json.RootElement));
    }

    [TestMethod]
    public void OpenMeteo_Parse_MapsCodesAndDays()
    {
        using var json = JsonDocument.Parse(OpenMeteoSample);

        var weather = OpenMeteoWeatherSource.Parse(json.RootElement, "Home");

        Assert.AreEqual("cloudy", weather.Condition);
        Assert.AreEqual("°C", weather.Unit);
        Assert.AreEqual(7.5, weather.High);
        Assert.AreEqual(4.5, weather.Low);
        Assert.AreEqual(new DateOnly(2026, 12, 7), weather.Forecast[1].Day);
        Assert.AreEqual("rainy", weather.Forecast[1].Condition);
        Assert.AreEqual("pouring", weather.Forecast[2].Condition);
        Assert.AreEqual("sunny", weather.Forecast[4].Condition);
        Assert.AreEqual("snowy", weather.Forecast[5].Condition);
        Assert.AreEqual(18.3, weather.Forecast[2].Precipitation);
    }

    [TestMethod]
    public void OpenMeteo_RequestUri_UsesInvariantCoordinatesAndUnit()
    {
        var uri = OpenMeteoWeatherSource.RequestUri(new WeatherOptions { Latitude = 49.2827, Longitude = -123.1207, TemperatureUnit = "fahrenheit" });

        StringAssert.StartsWith(uri.ToString(), "https://api.open-meteo.com/v1/forecast?latitude=49.2827&longitude=-123.1207");
        StringAssert.Contains(uri.ToString(), "temperature_unit=fahrenheit");
        StringAssert.Contains(uri.ToString(), "forecast_days=6");
    }

    private MetricStore NewStore() => new(m_metricsPath, new FixedTimeProvider(s_now), NullLogger<MetricStore>.Instance);

    private static DashboardService NewService(RouteHandler handler, DashboardOptions options, MetricStore store, TimeProvider? time = null)
    {
        var factory = new SingleClientFactory(handler);
        var homeAssistant = new HomeAssistantClient(factory);
        IDashboardSource[] sources =
        [
            new MetricsSource(store, homeAssistant, NullLogger<MetricsSource>.Instance),
            new OpenMeteoWeatherSource(factory),
            new HomeStateSource(homeAssistant, NullLogger<HomeStateSource>.Instance),
            new DogTaggerSource(factory, NullLogger<DogTaggerSource>.Instance),
            new FloppySchnauzerSource(factory),
            new ServiceChecksSource(factory),
            new CountdownSource(homeAssistant),
        ];
        return new DashboardService(sources, new FixedOptionsMonitor(options), time ?? new FixedTimeProvider(s_now), NullLogger<DashboardService>.Instance);
    }
}
