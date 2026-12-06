using System.Net;
using System.Net.Http.Json;
using TrmnlByos.Dashboard;
using TrmnlByos.Models;

namespace TrmnlByos.Tests;

[TestClass]
public class TrmnlDashboardTests
{
    private const string s_DashboardDeviceId = "11:22:33:44:55:66";
    private const string s_UploadDeviceId = "AA:BB:CC:DD:EE:FF";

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
            ["Dashboard:Devices:0:Id"] = s_DashboardDeviceId,
            ["Dashboard:Devices:0:Name"] = "TRMNL-001",
            ["Dashboard:Devices:0:Layout"] = "home",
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
        request.Headers.Add("ID", s_DashboardDeviceId);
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
    public async Task Dashboard_DisplayPoll_UnmappedDevice_KeepsUploadFlow()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/display");
        request.Headers.Add("ID", s_UploadDeviceId);
        request.Headers.Add("REFRESH_RATE", "123");

        var response = await m_client.SendAsync(request);

        var display = await response.Content.ReadFromJsonAsync<DisplayResponse>();
        Assert.IsNotNull(display);
        Assert.AreEqual(123, display.refresh_rate);
        Assert.AreEqual("aa:bb:cc:dd:ee:ff.jpg", display.filename);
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
    public void Renderer_EmptySnapshot_DrawsPlaceholdersWithoutThrowing()
    {
        using var renderer = new DashboardRenderer();
        var empty = new DashboardSnapshot(DateTimeOffset.UtcNow, null, null, [], null, null, null, [], []);
        var context = new RenderContext("TRMNL", DateTimeOffset.UtcNow, TimeZoneInfo.Utc, 3.7, -70);

        AssertOneBitPng(renderer.RenderPng(empty, DashboardLayouts.Home, context));
        AssertOneBitPng(renderer.RenderPng(empty, DashboardLayouts.Schnorbit, context));
    }

    [TestMethod]
    public void Math_AggregateDaily_LeavesGapsForDaysWithoutReadings()
    {
        var today = new DateOnly(2026, 12, 6);
        var points = new[]
        {
            (new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero), 10.0),
            (new DateTimeOffset(2026, 12, 4, 20, 0, 0, TimeSpan.Zero), 30.0),
            (new DateTimeOffset(2026, 12, 6, 9, 0, 0, TimeSpan.Zero), 5.0),
        };

        var daily = DashboardMath.AggregateDaily(points, TimeZoneInfo.Utc, today, 3, "max");

        Assert.AreEqual(3, daily.Count);
        Assert.AreEqual(30.0, daily[0].Value);
        Assert.IsTrue(double.IsNaN(daily[1].Value));
        Assert.AreEqual(5.0, daily[2].Value);
        Assert.AreEqual(20.0, DashboardMath.AggregateDaily(points, TimeZoneInfo.Utc, today, 3, "mean")[0].Value);
    }

    [TestMethod]
    public void Math_FormatDuration_MatchesPhoneStyle()
    {
        Assert.AreEqual("32m 42s", DashboardMath.FormatDuration(32.7));
        Assert.AreEqual("1h 05m", DashboardMath.FormatDuration(65));
        Assert.AreEqual("45s", DashboardMath.FormatDuration(0.75));
    }

    [TestMethod]
    public void Math_NiceStep_PicksRoundNumbers()
    {
        Assert.AreEqual(20.0, DashboardMath.NiceStep(88.5));
        Assert.AreEqual(1.0, DashboardMath.NiceStep(0));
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
