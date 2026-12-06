// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Models;

/// <summary>A device the server has seen, as the landing page shows it.</summary>
/// <param name="Id">The device's MAC address, in uppercase.</param>
/// <param name="LastSeen">When it last called the server.</param>
public sealed record ScreenInfo(string Id, DateTimeOffset LastSeen)
{
    /// <summary>The header name from <c>Dashboard:Devices</c>, or the ID.</summary>
    public string? Name { get; init; }

    /// <summary>The <c>Model</c> header, such as <c>og</c>.</summary>
    public string? Model { get; init; }

    /// <summary>The <c>FW-Version</c> header, such as <c>1.8.20</c>.</summary>
    public string? Firmware { get; init; }

    /// <summary>The <c>Battery-Voltage</c> header.</summary>
    public double? BatteryVoltage { get; init; }

    /// <summary>The <c>RSSI</c> header, in dBm.</summary>
    public int? WifiRssi { get; init; }

    /// <summary>The layout it shows: a mapped layout, or <c>setup</c>.</summary>
    public string? Layout { get; init; }

    /// <summary>The path of the last image drawn for it, such as <c>/screens/{hash}.png</c>.</summary>
    public string? ImagePath { get; init; }
}
