// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Models;

public sealed record ScreenInfo(
    string Id,
    string Name,
    string? Description,
    DateTimeOffset LastUpdated,
    DateTimeOffset LastScreenFetched,
    string? ImagePath,
    string DeviceId,
    string? Model,
    string? Firmware,
    int? RefreshRate,
    DateTimeOffset LastSeen
)
{
    /// <summary>Battery voltage from the last display poll, when the firmware sent it.</summary>
    public double? BatteryVoltage { get; init; }

    /// <summary>Wi-Fi signal strength (dBm) from the last display poll, when the firmware sent it.</summary>
    public int? WifiRssi { get; init; }

    /// <summary>Dashboard layout this device shows, or null when it shows uploaded images.</summary>
    public string? Layout { get; init; }
}
