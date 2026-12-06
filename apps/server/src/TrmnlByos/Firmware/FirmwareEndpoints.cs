// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using Microsoft.AspNetCore.Http.Extensions;
using TrmnlByos.Dashboard;
using TrmnlByos.Models;
using TrmnlByos.Screens;

namespace TrmnlByos.Firmware;

/// <summary>
/// The endpoints the TRMNL firmware calls, and the images it fetches. The shapes follow the
/// firmware's own parsers; see docs/specs/firmware-api.md.
/// </summary>
internal static class FirmwareEndpoints
{
    public static void MapFirmware(this WebApplication app)
    {
        app.MapGet("/api/setup", Setup);
        app.MapPost("/api/log", Log);
        app.MapGet("/api/display", DisplayAsync);
        app.MapGet("/screens/{name}.png", (string name, ScreenStore store) =>
            store.FindImage(name) is { } png ? Results.File(png, "image/png") : Results.NotFound());
    }

    // GET /api/setup. The firmware treats any status but 200 as a failed setup. An empty
    // image_url makes it draw its own setup screen with friendly_id and message.
    private static IResult Setup(HttpRequest request, ScreenStore store, TimeProvider time, ILogger<ScreenStore> logger)
    {
        var deviceId = FirmwareHeaders.DeviceId(request);
        store.Record(Seen(request, deviceId, time));
        logger.LogInformation("Device setup: {DeviceId}", deviceId);

        return Results.Ok(new SetupResponse(
            status: 200,
            api_key: deviceId,
            friendly_id: deviceId,
            image_url: string.Empty,
            message: "Connected. Map this ID to a dashboard."));
    }

    // POST /api/log.
    private static IResult Log(LogRequest logRequest, ILogger<ScreenStore> logger)
    {
        foreach (var entry in logRequest.logs)
        {
            logger.LogInformation(
                "Device telemetry: FW {FirmwareVersion} | Battery {BatteryVoltage}V | WiFi {WiFiSignal}dBm | Heap {FreeHeap}B | {Message}",
                entry.firmware_version, entry.battery_voltage, entry.wifi_signal, entry.free_heap_size, entry.message);
        }

        return Results.NoContent();
    }

    // GET /api/display. Draws the device's layout, or the setup screen when it isn't mapped.
    private static async Task<IResult> DisplayAsync(
        HttpRequest request,
        ScreenStore store,
        DashboardService dashboards,
        TimeProvider time,
        ILogger<ScreenStore> logger,
        CancellationToken cancellationToken)
    {
        var deviceId = FirmwareHeaders.DeviceId(request);
        var (layout, name) = dashboards.ResolveDevice(deviceId);
        var seen = Seen(request, deviceId, time) with { Name = name, Layout = layout.Id };

        var png = await dashboards.RenderAsync(layout, name, seen.BatteryVoltage, seen.WifiRssi, cancellationToken).ConfigureAwait(false);
        var imagePath = store.AddImage(deviceId, png);
        store.Record(seen with { ImagePath = imagePath });

        var filename = Path.GetFileName(imagePath);
        logger.LogInformation("Display poll: {DeviceId} | Layout: {Layout} | Image: {Filename}", deviceId, layout.Id, filename);

        return Results.Ok(new DisplayResponse(
            status: 0, // Success. The firmware treats 202 as "not registered yet" and 500 as "reset".
            filename: filename,
            firmware_url: string.Empty,
            firmware_version: string.Empty,
            image_url: UriHelper.BuildAbsolute(request.Scheme, request.Host, request.PathBase, imagePath),
            image_url_timeout: 0,
            refresh_rate: dashboards.RefreshSeconds,
            reset_firmware: false,
            special_function: "none",
            update_firmware: false));
    }

    private static ScreenInfo Seen(HttpRequest request, string deviceId, TimeProvider time) =>
        new(deviceId, time.GetUtcNow())
        {
            Model = FirmwareHeaders.Model(request),
            Firmware = FirmwareHeaders.FirmwareVersion(request),
            BatteryVoltage = FirmwareHeaders.BatteryVoltage(request),
            WifiRssi = FirmwareHeaders.Rssi(request),
        };
}
