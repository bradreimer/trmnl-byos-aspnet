// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TrmnlByos.Models;

namespace TrmnlByos.Tests;

[TestClass]
public class TrmnlWorkflowTests
{
    private TrmnlWebApplicationFactory m_factory = null!;
    private HttpClient m_client = null!;
    private const string s_TestDeviceId = "AA:BB:CC:DD:EE:FF";

    [TestInitialize]
    public async Task Initialize()
    {
        m_factory = new TrmnlWebApplicationFactory();
        m_client = m_factory.CreateClient();
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        m_client.Dispose();
        await m_factory.DisposeAsync();
    }

    [TestMethod]
    public async Task Workflow_DeviceSetup_ReturnsValidSetupResponse()
    {
        // Arrange
        m_client.DefaultRequestHeaders.Add("ID", s_TestDeviceId);

        // Act
        var response = await m_client.GetAsync("/api/setup");

        // Assert
        Assert.AreEqual(200, (int)response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<SetupResponse>();
        Assert.IsNotNull(result);
        Assert.AreEqual(200, result.status, "the firmware rejects any other status");
        Assert.AreEqual(s_TestDeviceId, result.api_key);
        Assert.AreEqual(s_TestDeviceId, result.friendly_id);
        Assert.AreEqual(string.Empty, result.image_url, "empty, so the firmware draws its own setup screen");
        Assert.IsFalse(string.IsNullOrEmpty(result.message));
    }

    [TestMethod]
    public async Task Workflow_DisplayPoll_UnmappedDevice_ServesSetupScreen()
    {
        // Arrange
        m_client.DefaultRequestHeaders.Add("ID", s_TestDeviceId.ToLowerInvariant());

        // Act
        var response = await m_client.GetAsync("/api/display");

        // Assert
        Assert.AreEqual(200, (int)response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<DisplayResponse>();
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.status);
        Assert.AreEqual(20, result.filename.Length, "16 hex digits and .png, within the firmware's 31-character file names");
        Assert.IsTrue(result.filename.EndsWith(".png", StringComparison.Ordinal), result.filename);
        Assert.IsTrue(result.image_url.StartsWith("http://", StringComparison.Ordinal), "the firmware needs an absolute URL");
        Assert.IsTrue(result.image_url.EndsWith("/screens/" + result.filename, StringComparison.Ordinal));
        Assert.AreEqual(300, result.refresh_rate, "the dashboard refresh rate, not the device's own");
        Assert.IsFalse(result.reset_firmware);
        Assert.IsFalse(result.update_firmware);

        var image = await m_client.GetAsync(new Uri(result.image_url).PathAndQuery);
        Assert.AreEqual(HttpStatusCode.OK, image.StatusCode);
        Assert.AreEqual("image/png", image.Content.Headers.ContentType?.MediaType);
    }

    [TestMethod]
    public async Task Workflow_UnknownImage_Returns404()
    {
        var response = await m_client.GetAsync("/screens/0000.png");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Workflow_DeviceLogsData_Returns204()
    {
        // Arrange
        m_client.DefaultRequestHeaders.Add("ID", s_TestDeviceId);
        var logRequest = new LogRequest(new[]
        {
            new LogEntry(
                id: 1,
                message: "Test log entry",
                wifi_status: "connected",
                created_at: DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                sleep_duration: 30,
                refresh_rate: 100,
                free_heap_size: 165000,
                max_alloc_size: 180000,
                source_path: "src/main.cpp",
                wake_reason: "timer",
                firmware_version: "1.5.2",
                retry: 1,
                battery_voltage: 3.8f,
                source_line: 100,
                special_function: "none",
                wifi_signal: -65
            )
        });

        // Act
        var response = await m_client.PostAsJsonAsync("/api/log", logRequest);

        // Assert
        Assert.AreEqual(204, (int)response.StatusCode);
    }

    [TestMethod]
    public async Task Workflow_HealthCheck_Returns200()
    {
        // Act
        var response = await m_client.GetAsync("/health");

        // Assert
        Assert.AreEqual(200, (int)response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.IsNotNull(result);
        Assert.AreEqual("ok", result["status"].ToString());
        Assert.IsTrue(result["service"].ToString()!.Contains("trmnl"));
        Assert.AreEqual("dev", result["version"].ToString(), "outside an image the version is dev");
    }

    [TestMethod]
    public async Task Workflow_LandingPage_ShowsTheDeviceFromItsHeaders()
    {
        // Arrange
        m_client.DefaultRequestHeaders.Add("ID", s_TestDeviceId);
        m_client.DefaultRequestHeaders.Add("Model", "og");
        m_client.DefaultRequestHeaders.Add("FW-Version", "1.8.20");
        m_client.DefaultRequestHeaders.Add("Battery-Voltage", "3.92");
        await m_client.GetAsync("/api/setup");
        await m_client.GetAsync("/api/display");

        // Act
        var response = await m_client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.AreEqual(200, (int)response.StatusCode);
        Assert.AreEqual("text/html", response.Content.Headers.ContentType?.MediaType);
        StringAssert.Contains(html, "Active TRMNL devices");
        StringAssert.Contains(html, s_TestDeviceId);
        StringAssert.Contains(html, "og");
        StringAssert.Contains(html, "1.8.20");
        StringAssert.Contains(html, "3.92 V");
        StringAssert.Contains(html, "the setup screen");
        StringAssert.Contains(html, "/screens/");
    }

    [TestMethod]
    public async Task Workflow_LandingPage_NoMappedDevices_SaysHowToMapOne()
    {
        var html = await m_client.GetStringAsync("/");

        StringAssert.Contains(html, "No devices are mapped yet");
        StringAssert.Contains(html, "Dashboard__Devices__0__Id");
        StringAssert.Contains(html, "Dashboard__Devices__0__Layout");
    }
}
