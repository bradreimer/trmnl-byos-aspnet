// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Net.Mime;
using Microsoft.AspNetCore.Http.Extensions;
using TrmnlByos.Dashboard;
using TrmnlByos.Models;
using TrmnlByos.Screens;

namespace TrmnlByos.Firmware;

/// <summary>
/// The endpoints the TRMNL firmware calls, and the upload endpoints for devices that show pushed
/// images. The shapes follow the BYOS API spec; see docs/specs/firmware-api.md.
/// </summary>
internal static class FirmwareEndpoints
{
    public static void MapFirmware(this WebApplication app)
    {
        app.MapGet("/api/setup", Setup);
        app.MapPost("/api/log", Log);
        app.MapGet("/api/display", DisplayAsync);
        app.MapPost("/api/screens/{id}/image", UploadAsync);
        app.MapGet("/screens/{id}.jpg", (string id, ScreenStore store) => ServeImage(store, id, ".jpg", "image/jpeg"));
        app.MapGet("/screens/{id}.png", (string id, ScreenStore store) => ServeImage(store, id, ".png", "image/png"));
    }

    // GET /api/setup. The firmware treats any status but 200 as a failed setup.
    private static IResult Setup(HttpRequest request, ScreenStore store, TimeProvider time, ILogger<ScreenStore> logger)
    {
        var deviceId = FirmwareHeaders.DeviceId(request);
        var screenId = deviceId.ToLowerInvariant();
        var state = (
            Now: time.GetUtcNow(),
            DeviceId: deviceId,
            Model: FirmwareHeaders.Model(request),
            Firmware: FirmwareHeaders.FirmwareVersion(request),
            RefreshRate: FirmwareHeaders.RefreshRate(request));

        var screen = store.Screens.AddOrUpdate(
            screenId,
            static (key, s) => new ScreenInfo(key, $"Screen {key}", DateTimeOffset.MinValue, DateTimeOffset.MinValue, null, s.DeviceId, s.Model, s.Firmware, s.RefreshRate, s.Now),
            static (_, existing, s) => existing with
            {
                LastSeen = s.Now,
                DeviceId = s.DeviceId,
                Model = FirmwareHeaders.PreferValue(s.Model, existing.Model),
                Firmware = FirmwareHeaders.PreferValue(s.Firmware, existing.Firmware),
                RefreshRate = s.RefreshRate,
            },
            state);

        logger.LogInformation("Device setup: {DeviceId}", deviceId);

        return Results.Ok(new SetupResponse(
            status: 200,
            api_key: deviceId,
            friendly_id: screenId.ToUpperInvariant(),
            image_url: screen.ImagePath ?? $"/screens/{screenId}.jpg",
            message: "Welcome to TRMNL BYOS"));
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

    // GET /api/display. A device mapped to a dashboard gets a freshly drawn image; any other
    // device gets its latest upload.
    private static async Task<IResult> DisplayAsync(
        HttpRequest request,
        ScreenStore store,
        DashboardService dashboards,
        TimeProvider time,
        ILogger<ScreenStore> logger,
        CancellationToken cancellationToken)
    {
        var deviceId = FirmwareHeaders.DeviceId(request);
        var screenId = deviceId.ToLowerInvariant();
        var refreshRate = FirmwareHeaders.RefreshRate(request);
        var dashboard = dashboards.ResolveDevice(deviceId);
        var state = (
            Now: time.GetUtcNow(),
            DeviceId: deviceId,
            Model: FirmwareHeaders.Model(request),
            Firmware: FirmwareHeaders.FirmwareVersion(request),
            RefreshRate: refreshRate,
            Battery: FirmwareHeaders.BatteryVoltage(request),
            Rssi: FirmwareHeaders.Rssi(request),
            Layout: dashboard?.Layout.Id);

        var screen = store.Screens.AddOrUpdate(
            screenId,
            static (key, s) => new ScreenInfo(key, $"Screen {key}", DateTimeOffset.MinValue, s.Now, null, s.DeviceId, s.Model, s.Firmware, s.RefreshRate, s.Now)
            {
                BatteryVoltage = s.Battery,
                WifiRssi = s.Rssi,
                Layout = s.Layout,
            },
            static (_, existing, s) => existing with
            {
                LastScreenFetched = s.Now,
                LastSeen = s.Now,
                DeviceId = s.DeviceId,
                Model = FirmwareHeaders.PreferValue(s.Model, existing.Model),
                Firmware = FirmwareHeaders.PreferValue(s.Firmware, existing.Firmware),
                RefreshRate = s.RefreshRate,
                BatteryVoltage = s.Battery ?? existing.BatteryVoltage,
                WifiRssi = s.Rssi ?? existing.WifiRssi,
                Layout = s.Layout,
            },
            state);

        if (dashboard is { } selected)
        {
            // Draw it now, store it like an upload, and let the device sleep longer.
            var png = await dashboards.RenderAsync(
                selected.Layout,
                selected.Name ?? screenId.ToUpperInvariant(),
                screen.BatteryVoltage,
                screen.WifiRssi,
                cancellationToken).ConfigureAwait(false);
            screen = await store.StoreImageAsync(screenId, deviceId, png, ".png").ConfigureAwait(false);
            refreshRate = dashboards.RefreshSeconds;
        }

        var imagePath = screen.ImagePath ?? $"/screens/{screenId}.jpg";
        var filename = Path.GetFileName(imagePath);

        logger.LogInformation("Display poll: {DeviceId} | Image: {Filename} | Refresh: {RefreshRate}s", deviceId, filename, refreshRate);

        return Results.Ok(new DisplayResponse(
            status: 0, // Success. The firmware treats 202 as "not registered yet" and 500 as "reset".
            filename: filename,
            firmware_url: UriHelper.BuildAbsolute(request.Scheme, request.Host, request.PathBase, "/firmware/latest.bin"),
            firmware_version: "1.0.0",
            image_url: UriHelper.BuildAbsolute(request.Scheme, request.Host, request.PathBase, imagePath),
            image_url_timeout: 0,
            refresh_rate: refreshRate,
            reset_firmware: false,
            special_function: "none",
            update_firmware: false));
    }

    // POST /api/screens/{id}/image. The body is the image.
    private static async Task<IResult> UploadAsync(string id, HttpRequest request, ScreenStore store, ILogger<ScreenStore> logger)
    {
        var normalizedId = id.ToLowerInvariant();
        if (request.ContentLength is long length && length > store.MaxImageBytes)
        {
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        var contentType = request.ContentType ?? MediaTypeNames.Image.Jpeg;
        var mediaType = contentType.Split(';', 2, StringSplitOptions.TrimEntries)[0];
        if (!mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest("Content-Type must be image/*");
        }

        var extension = string.Equals(mediaType, "image/png", StringComparison.OrdinalIgnoreCase) ? ".png" : ".jpg";

        using var buffer = new MemoryStream();
        await request.Body.CopyToAsync(buffer).ConfigureAwait(false);
        var bytes = buffer.ToArray();
        if (bytes.Length > store.MaxImageBytes)
        {
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        var screen = await store.StoreImageAsync(normalizedId, id, bytes, extension).ConfigureAwait(false);
        var hash = Path.GetFileNameWithoutExtension(screen.ImagePath!);
        logger.LogInformation("Image uploaded: {ScreenId} | Type: {ContentType} | Hash: {Hash}", normalizedId, contentType, hash[..8]);

        return Results.Ok(new { id = normalizedId, path = screen.ImagePath! });
    }

    // GET /screens/{id}.jpg and .png. IDs are matched in lowercase, as uploads store them.
    private static IResult ServeImage(ScreenStore store, string id, string extension, string contentType)
    {
        var path = Path.Combine(store.DataDirectory, $"{Path.GetFileName(id.ToLowerInvariant())}{extension}");
        return File.Exists(path) ? Results.File(path, contentType) : Results.NotFound();
    }
}
