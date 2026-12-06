using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TrmnlByos.Dashboard;

namespace TrmnlByos.Tests;

[TestClass]
public class DashboardDataServiceTests
{
    private static readonly DateTimeOffset s_now = new(2026, 12, 6, 18, 30, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task Snapshot_ParsesHomeAssistantAndSchnorbitServices()
    {
        var handler = new RouteHandler(new Dictionary<string, (HttpStatusCode, string)>
        {
            ["GET ha/api/states/sensor.ea_time"] = (HttpStatusCode.OK, """{"state":"32.7","attributes":{"unit_of_measurement":"min","friendly_name":"EA time"},"last_changed":"2026-12-06T18:00:00Z"}"""),
            ["GET ha/api/history/period/"] = (HttpStatusCode.OK, """[[{"state":"10","last_changed":"2026-12-05T10:00:00Z"},{"state":"25","last_changed":"2026-12-05T20:00:00Z"},{"state":"unavailable","last_changed":"2026-12-06T01:00:00Z"},{"state":"12","last_changed":"2026-12-06T08:00:00Z"}]]"""),
            ["GET ha/api/states/weather.home"] = (HttpStatusCode.OK, """{"state":"rainy","attributes":{"temperature":7.5,"temperature_unit":"°C","friendly_name":"Home"},"last_changed":"2026-12-06T18:00:00Z"}"""),
            ["POST ha/api/services/weather/get_forecasts"] = (HttpStatusCode.OK, """{"changed_states":[],"service_response":{"weather.home":{"forecast":[{"datetime":"2026-12-06T12:00:00+00:00","condition":"rainy","temperature":8,"templow":4},{"datetime":"2026-12-07T12:00:00+00:00","condition":"sunny","temperature":9,"templow":2}]}}}"""),
            ["GET ha/api/states/sensor.indoor_temperature"] = (HttpStatusCode.OK, """{"state":"21.44","attributes":{"unit_of_measurement":"°C"},"last_changed":"2026-12-06T18:00:00Z"}"""),
            ["GET ha/api/states/sensor.indoor_humidity"] = (HttpStatusCode.OK, """{"state":"41","attributes":{"unit_of_measurement":"%"},"last_changed":"2026-12-06T18:00:00Z"}"""),
            ["GET ha/api/states/binary_sensor.front_door"] = (HttpStatusCode.OK, """{"state":"off","attributes":{},"last_changed":"2026-12-06T17:32:00Z"}"""),
            ["GET tagger/metrics/pets-per-library"] = (HttpStatusCode.OK, """{"libraries":[{"library":"a","dogs_detected":10,"dogs_identified":8,"cats_detected":5,"cats_identified":4},{"library":"b","dogs_detected":1,"dogs_identified":1,"cats_detected":0,"cats_identified":0}]}"""),
            ["GET tagger/metrics/friends-in-frame"] = (HttpStatusCode.OK, """{"nodes":[{"id":1,"name":"Rory","species":"cat","image_count":4},{"id":2,"name":"Hermann","species":"dog","image_count":9}],"edges":[]}"""),
            ["GET floppy/api/scores/top"] = (HttpStatusCode.OK, """{"week":[{"name":"Brad","score":41,"achievedAt":"2026-12-06T10:00:00Z"}],"year":[],"allTime":[]}"""),
            ["GET up/health"] = (HttpStatusCode.OK, "ok"),
            ["GET down/health"] = (HttpStatusCode.ServiceUnavailable, "no"),
        });

        var options = new DashboardOptions
        {
            TimeZone = "UTC",
            HomeAssistant = new HomeAssistantOptions
            {
                BaseUrl = "http://test/ha",
                Token = "token",
                Hero = new HeroMetricOptions { Entity = "sensor.ea_time", Label = "EA", Unit = "min", Days = 3, Aggregate = "max" },
                WeatherEntity = "weather.home",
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

        var service = new DashboardDataService(
            new SingleClientFactory(handler),
            new FixedOptionsMonitor(options),
            NullLogger<DashboardDataService>.Instance,
            new FixedTimeProvider(s_now));

        var snapshot = await service.GetSnapshotAsync(CancellationToken.None);

        Assert.IsNotNull(snapshot.Hero);
        Assert.AreEqual("EA", snapshot.Hero.Label);
        Assert.AreEqual(32.7, snapshot.Hero.Value, 0.001);
        Assert.IsTrue(snapshot.Hero.IsDuration);
        Assert.AreEqual(3, snapshot.Hero.Daily.Count);
        Assert.IsTrue(double.IsNaN(snapshot.Hero.Daily[0].Value));
        Assert.AreEqual(25, snapshot.Hero.Daily[1].Value);
        Assert.AreEqual(12, snapshot.Hero.Daily[2].Value);

        Assert.IsNotNull(snapshot.Weather);
        Assert.AreEqual("rainy", snapshot.Weather.Condition);
        Assert.AreEqual(7.5, snapshot.Weather.Temperature);
        Assert.AreEqual(8, snapshot.Weather.High);
        Assert.AreEqual(2, snapshot.Weather.Forecast.Count);

        Assert.AreEqual(2, snapshot.Sensors.Count);
        Assert.AreEqual("21.4 °C", snapshot.Sensors[0].Value);
        Assert.AreEqual("41%", snapshot.Sensors[1].Value);

        Assert.IsNotNull(snapshot.Activity);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 6, 17, 32, 0, TimeSpan.Zero), snapshot.Activity.LastChanged);

        Assert.IsNotNull(snapshot.Pack);
        Assert.AreEqual(16, snapshot.Pack.Detected);
        Assert.AreEqual(13, snapshot.Pack.Identified);
        Assert.AreEqual("Hermann", snapshot.Pack.TopPets[0].Name);

        Assert.AreEqual(1, snapshot.WeeklyScores.Count);
        Assert.AreEqual(41, snapshot.WeeklyScores[0].Score);

        Assert.AreEqual(2, snapshot.Services.Count);
        Assert.IsTrue(snapshot.Services.Single(s => s.Name == "Up").IsUp);
        Assert.IsFalse(snapshot.Services.Single(s => s.Name == "Down").IsUp);

        Assert.IsTrue(handler.SawBearerToken, "Home Assistant calls must send the token.");
    }

    [TestMethod]
    public async Task Snapshot_FailingSource_LeavesOnlyThatCardEmpty()
    {
        var handler = new RouteHandler(new Dictionary<string, (HttpStatusCode, string)>
        {
            ["GET floppy/api/scores/top"] = (HttpStatusCode.OK, """{"week":[{"name":"Wendi","score":37}],"year":[],"allTime":[]}"""),
        });
        var options = new DashboardOptions
        {
            HomeAssistant = new HomeAssistantOptions { BaseUrl = "http://test/ha", WeatherEntity = "weather.home" },
            DogTaggerUrl = "http://test/tagger",
            FloppySchnauzerUrl = "http://test/floppy",
        };
        var service = new DashboardDataService(
            new SingleClientFactory(handler),
            new FixedOptionsMonitor(options),
            NullLogger<DashboardDataService>.Instance,
            new FixedTimeProvider(s_now));

        var snapshot = await service.GetSnapshotAsync(CancellationToken.None);

        Assert.IsNull(snapshot.Weather);
        Assert.IsNull(snapshot.Pack);
        Assert.AreEqual("Wendi", snapshot.WeeklyScores.Single().Name);
    }

    private sealed class RouteHandler(Dictionary<string, (HttpStatusCode Status, string Body)> routes) : HttpMessageHandler
    {
        public bool SawBearerToken { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Headers.Authorization is { Scheme: "Bearer", Parameter: "token" })
            {
                SawBearerToken = true;
            }

            var path = request.RequestUri!.AbsolutePath.TrimStart('/');
            var key = $"{request.Method} {Uri.UnescapeDataString(path)}";
            var match = routes.Keys.Where(k => key.StartsWith(k, StringComparison.Ordinal)).OrderByDescending(k => k.Length).FirstOrDefault();
            var (status, body) = match is null ? (HttpStatusCode.NotFound, "") : routes[match];
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }

    private sealed class SingleClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class FixedOptionsMonitor(DashboardOptions value) : IOptionsMonitor<DashboardOptions>
    {
        public DashboardOptions CurrentValue => value;

        public DashboardOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<DashboardOptions, string?> listener) => null;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
