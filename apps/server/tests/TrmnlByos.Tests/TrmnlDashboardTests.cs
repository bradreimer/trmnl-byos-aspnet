// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using TrmnlByos.Dashboard;
using TrmnlByos.Models;

namespace TrmnlByos.Tests;

[TestClass]
public class TrmnlDashboardTests
{
    private const string DashboardDeviceId = "11:22:33:44:55:66";
    private const string UnmappedDeviceId = "AA:BB:CC:DD:EE:FF";
    private const string PlannedDeviceId = "22:33:44:55:66:77";

    private TrmnlWebApplicationFactory m_factory = null!;
    private HttpClient m_client = null!;

    [TestInitialize]
    public void Initialize()
    {
        m_factory = new TrmnlWebApplicationFactory(new Dictionary<string, string?>
        {
            ["Dashboard:Demo"] = "true",
            ["Dashboard:TimeZone"] = "UTC",
            ["Dashboard:RefreshSeconds"] = "600",
            ["Dashboard:Devices:0:Id"] = DashboardDeviceId,
            ["Dashboard:Devices:0:Name"] = "TRMNL-001",
            ["Dashboard:Devices:0:Layout"] = "home",
            ["Dashboard:Devices:1:Id"] = PlannedDeviceId,
            ["Dashboard:Devices:1:Name"] = "Hall <&> TRMNL",
            ["Dashboard:Devices:1:Layout"] = "schnorbit",
            ["Dashboard:Metrics:0:Id"] = "steps",
            ["Dashboard:Metrics:0:Label"] = "Steps",
            ["Dashboard:Layouts:0:Id"] = "weather-only",
            ["Dashboard:Layouts:0:Slots:0:Card"] = "weather",
            ["Dashboard:Layouts:0:Slots:0:X"] = "10",
            ["Dashboard:Layouts:0:Slots:0:Y"] = "44",
            ["Dashboard:Layouts:0:Slots:0:Width"] = "780",
            ["Dashboard:Layouts:0:Slots:0:Height"] = "426",
        });
        m_client = m_factory.CreateClient();
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        m_client.Dispose();
        await m_factory.DisposeAsync();
    }

    [TestMethod]
    [DataRow("home")]
    [DataRow("schnorbit")]
    public async Task Dashboard_Preview_ReturnsOneBitPng800x480(string layout)
    {
        var response = await m_client.GetAsync($"/dashboards/{layout}.png?device=TEST");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("image/png", response.Content.Headers.ContentType?.MediaType);
        AssertOneBitPng(await response.Content.ReadAsByteArrayAsync());
    }

    [TestMethod]
    public async Task Dashboard_Preview_UnknownLayout_ReturnsNotFound()
    {
        var response = await m_client.GetAsync("/dashboards/nope.png");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Dashboard_DisplayPoll_MappedDevice_ServesRenderedPngWithDashboardRefreshRate()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/display");
        request.Headers.Add("ID", DashboardDeviceId);
        request.Headers.Add("Battery-Voltage", "3.9");
        request.Headers.Add("RSSI", "-61");

        var response = await m_client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var display = await response.Content.ReadFromJsonAsync<DisplayResponse>();
        Assert.IsNotNull(display);
        Assert.AreEqual(600, display.refresh_rate);
        Assert.IsTrue(display.filename.EndsWith(".png", StringComparison.Ordinal), display.filename);

        var image = await m_client.GetAsync(new Uri(display.image_url).PathAndQuery);
        Assert.AreEqual(HttpStatusCode.OK, image.StatusCode);
        AssertOneBitPng(await image.Content.ReadAsByteArrayAsync());
    }

    [TestMethod]
    public async Task Dashboard_DisplayPoll_UnmappedDevice_ServesSetupScreenWithDashboardRefreshRate()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/display");
        request.Headers.Add("ID", UnmappedDeviceId);
        request.Headers.Add("Refresh-Rate", "123");

        var response = await m_client.SendAsync(request);

        var display = await response.Content.ReadFromJsonAsync<DisplayResponse>();
        Assert.IsNotNull(display);
        Assert.AreEqual(600, display.refresh_rate);
        var image = await m_client.GetAsync(new Uri(display.image_url).PathAndQuery);
        AssertOneBitPng(await image.Content.ReadAsByteArrayAsync());
    }

    [TestMethod]
    public async Task Dashboard_PostNote_ReturnsStoredNote()
    {
        var response = await m_client.PostAsJsonAsync("/api/dashboard/note", new NoteRequest("Nice hat!", "Doorbell"));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var note = await response.Content.ReadFromJsonAsync<NoteResponse>();
        Assert.IsNotNull(note);
        Assert.AreEqual("Nice hat!", note.text);
        Assert.AreEqual("Doorbell", note.title);
    }

    [TestMethod]
    public async Task Dashboard_PostNote_EmptyText_ReturnsBadRequest()
    {
        var response = await m_client.PostAsJsonAsync("/api/dashboard/note", new NoteRequest(" ", null));

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Metrics_Push_StoresReadingAndShowsInDashboard()
    {
        var response = await m_client.PostAsJsonAsync("/api/metrics/steps", new MetricRequest(1234, null));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var stored = await response.Content.ReadFromJsonAsync<MetricResponse>();
        Assert.IsNotNull(stored);
        Assert.AreEqual("steps", stored.id);
        Assert.AreEqual(1234, stored.value);
    }

    [TestMethod]
    public async Task Metrics_Push_UnknownMetric_ReturnsNotFound()
    {
        var response = await m_client.PostAsJsonAsync("/api/metrics/nope", new MetricRequest(1, null));

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Metrics_Push_FutureTime_ReturnsBadRequest()
    {
        var response = await m_client.PostAsJsonAsync("/api/metrics/steps", new MetricRequest(1, DateTimeOffset.UtcNow.AddDays(1)));

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Dashboard_ConfiguredLayout_RendersAndReplacesNothingElse()
    {
        var response = await m_client.GetAsync("/dashboards/weather-only.png");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        AssertOneBitPng(await response.Content.ReadAsByteArrayAsync());
    }

    [TestMethod]
    public async Task Startup_InvalidDashboardSettings_FailsWithClearMessage()
    {
        await using var factory = new TrmnlWebApplicationFactory(new Dictionary<string, string?>
        {
            ["Dashboard:HomeAssistant:BaseUrl"] = "http://homeassistant:8123",
        });

        var error = Assert.ThrowsExactly<Microsoft.Extensions.Options.OptionsValidationException>(() => factory.CreateClient());
        StringAssert.Contains(error.Message, "Dashboard__HomeAssistant__Token");
    }

    [TestMethod]
    public async Task LandingPage_MappedDeviceNotSeen_ShowsItsPlannedScreen()
    {
        var html = await m_client.GetStringAsync("/");

        StringAssert.Contains(html, "Planned screens");
        StringAssert.Contains(html, PlannedDeviceId);
        StringAssert.Contains(html, "not seen yet");
        StringAssert.Contains(html, "/dashboards/schnorbit.png?device=Hall%20%3C%26%3E%20TRMNL");
    }

    [TestMethod]
    public async Task LandingPage_MappedDeviceSeen_ShowsWhenItWasLastSeen()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/display");
        request.Headers.Add("ID", DashboardDeviceId);
        await m_client.SendAsync(request);

        var html = await m_client.GetStringAsync("/");
        var planned = html[html.IndexOf("Planned screens", StringComparison.Ordinal)..html.IndexOf("<h2>Layouts</h2>", StringComparison.Ordinal)];

        StringAssert.Contains(planned, "TRMNL-001");
        StringAssert.Contains(planned, "just now");
        StringAssert.Contains(planned, "not seen yet", "the other mapped device hasn't polled");
    }

    [TestMethod]
    public async Task LandingPage_DeviceName_IsHtmlEncoded()
    {
        var html = await m_client.GetStringAsync("/");

        StringAssert.Contains(html, "Hall &lt;&amp;&gt; TRMNL");
        Assert.IsFalse(html.Contains("Hall <&> TRMNL", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task LandingPage_EveryLayout_IsAPreviewThatAnswersPng()
    {
        var html = await m_client.GetStringAsync("/");
        var sources = Regex.Matches(html, "<img [^>]*src=\"(/dashboards/[^\"]+)\"")
            .Select(m => WebUtility.HtmlDecode(m.Groups[1].Value))
            .ToList();

        foreach (var layout in new[] { "home", "schnorbit", "weather-only" })
        {
            CollectionAssert.Contains(sources, $"/dashboards/{layout}.png", $"the {layout} layout has a preview");
        }

        foreach (var source in sources)
        {
            var response = await m_client.GetAsync(source);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, source);
            AssertOneBitPng(await response.Content.ReadAsByteArrayAsync());
        }
    }

    private static void AssertOneBitPng(byte[] png)
    {
        byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        CollectionAssert.AreEqual(signature, png[..8]);
        Assert.AreEqual(DashboardRenderer.Width, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)));
        Assert.AreEqual(DashboardRenderer.Height, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));
        Assert.AreEqual(1, png[24], "bit depth");
        Assert.AreEqual(0, png[25], "color type");
    }
}
