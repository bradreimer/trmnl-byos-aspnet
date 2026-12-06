// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;

namespace TrmnlByos.Firmware;

/// <summary>
/// Reads the headers the TRMNL firmware sends, by the names firmware 1.5 to 1.8.20 use. See
/// docs/specs/firmware-api.md.
/// </summary>
internal static class FirmwareHeaders
{
    /// <summary>The refresh rate, in seconds, when the device doesn't send one.</summary>
    public const int DefaultRefreshRate = 100;

    public static string DeviceId(HttpRequest request) => Read(request, "ID") ?? "unknown";

    public static string? Read(HttpRequest request, string name)
    {
        var value = request.Headers[name].FirstOrDefault();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public static int RefreshRate(HttpRequest request) =>
        int.TryParse(Read(request, "Refresh-Rate"), out var parsed) && parsed > 0 ? parsed : DefaultRefreshRate;

    public static double? BatteryVoltage(HttpRequest request)
    {
        return double.TryParse(Read(request, "Battery-Voltage"), NumberStyles.Float, CultureInfo.InvariantCulture, out var volts) && volts > 0 ? volts : null;
    }

    public static string? Model(HttpRequest request) => Read(request, "Model");

    public static string? FirmwareVersion(HttpRequest request) => Read(request, "FW-Version");

    public static int? Rssi(HttpRequest request) =>
        int.TryParse(Read(request, "RSSI"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var rssi) ? rssi : null;

    public static string? PreferValue(string? incoming, string? existing) =>
        string.IsNullOrWhiteSpace(incoming) ? existing : incoming;
}
