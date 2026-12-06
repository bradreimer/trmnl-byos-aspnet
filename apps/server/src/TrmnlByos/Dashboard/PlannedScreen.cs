// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Dashboard;

/// <summary>A device mapped in <c>Dashboard:Devices</c>, whether or not it has polled yet.</summary>
/// <param name="Id">The device ID the firmware sends.</param>
/// <param name="Name">The header name: the mapped name, or the ID.</param>
/// <param name="Layout">The layout ID the device shows.</param>
public sealed record PlannedScreen(string Id, string Name, string Layout);
