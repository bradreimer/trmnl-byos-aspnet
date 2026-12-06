// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using Microsoft.Extensions.Options;
using TrmnlByos.Dashboard.Sources;

namespace TrmnlByos.Dashboard;

/// <summary>
/// Runs the sources, caches their data briefly so that two devices polling at once make one round
/// of calls, finds each device's layout, and renders it. Drawing itself is in the pure
/// <c>TrmnlByos.Dashboard</c> library. See ADR-006.
/// </summary>
public sealed class DashboardService
{
    public const string HttpClientName = "dashboard";

    private readonly IReadOnlyList<IDashboardSource> m_sources;
    private readonly IOptionsMonitor<DashboardOptions> m_options;
    private readonly TimeProvider m_timeProvider;
    private readonly ILogger<DashboardService> m_logger;
    private readonly SemaphoreSlim m_refreshLock = new(1, 1);

    private DashboardData? m_cached;
    private VisitorNote? m_note;

    public DashboardService(
        IEnumerable<IDashboardSource> sources,
        IOptionsMonitor<DashboardOptions> options,
        TimeProvider timeProvider,
        ILogger<DashboardService> logger)
    {
        m_sources = sources.ToList();
        m_options = options;
        m_timeProvider = timeProvider;
        m_logger = logger;
    }

    /// <summary>The dashboard's time zone.</summary>
    public TimeZoneInfo Zone => ResolveTimeZone(m_options.CurrentValue.TimeZone);

    /// <summary>Seconds a device sleeps between polls when it shows a dashboard.</summary>
    public int RefreshSeconds => Math.Max(60, m_options.CurrentValue.RefreshSeconds);

    /// <summary>Every layout ID: built-in ones and yours.</summary>
    public IEnumerable<string> LayoutIds =>
        Layouts.BuiltIn.Select(l => l.Id).Concat(m_options.CurrentValue.Layouts.Select(l => l.Id)).Distinct(StringComparer.OrdinalIgnoreCase);

    /// <summary>Every device in <c>Dashboard:Devices</c>, with the header name it shows.</summary>
    public IReadOnlyList<PlannedScreen> PlannedScreens =>
        m_options.CurrentValue.Devices.Select(d => new PlannedScreen(d.Id, d.Name ?? d.Id, d.Layout)).ToList();

    /// <summary>A configured layout, then a built-in one, or null.</summary>
    public DashboardLayout? FindLayout(string id)
    {
        var configured = m_options.CurrentValue.Layouts.FirstOrDefault(l => string.Equals(l.Id, id, StringComparison.OrdinalIgnoreCase));
        return configured?.ToLayout() ?? Layouts.BuiltIn.FirstOrDefault(l => string.Equals(l.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The layout and header name for a device: its mapping in <c>Dashboard:Devices</c>, or the
    /// setup layout and its ID when it isn't mapped.
    /// </summary>
    public (DashboardLayout Layout, string Name) ResolveDevice(string deviceId)
    {
        var device = m_options.CurrentValue.Devices.FirstOrDefault(d => string.Equals(d.Id, deviceId, StringComparison.OrdinalIgnoreCase));
        return device is not null && FindLayout(device.Layout) is { } layout
            ? (layout, device.Name ?? deviceId)
            : (Layouts.Setup, deviceId);
    }

    /// <summary>Stores a short message, such as a doorbell compliment, to show on the next render.</summary>
    public VisitorNote SetNote(string text, string? title)
    {
        ArgumentNullException.ThrowIfNull(text);
        var note = new VisitorNote(text.Trim(), string.IsNullOrWhiteSpace(title) ? null : title.Trim(), m_timeProvider.GetUtcNow());
        m_note = note;
        if (m_cached is { } cached)
        {
            m_cached = cached with { Note = note };
        }

        return note;
    }

    /// <summary>Drops the cached data, so the next render fetches again. Called after a metric push.</summary>
    public void Invalidate() => m_cached = null;

    /// <summary>Renders a layout for a device as a 1-bit PNG.</summary>
    public async Task<byte[]> RenderAsync(DashboardLayout layout, string deviceName, double? batteryVolts, int? wifiRssi, CancellationToken cancellationToken)
    {
        var data = await GetDataAsync(cancellationToken).ConfigureAwait(false);
        var context = new RenderContext(deviceName, m_timeProvider.GetUtcNow(), Zone, batteryVolts, wifiRssi);
        return DashboardRenderer.RenderPng(layout, data, context);
    }

    /// <summary>The data every card reads: sample data in demo mode, else cached or freshly fetched.</summary>
    public async Task<DashboardData> GetDataAsync(CancellationToken cancellationToken)
    {
        var options = m_options.CurrentValue;
        var now = m_timeProvider.GetUtcNow();

        if (options.Demo)
        {
            var demo = DemoData.Create(now, Zone);
            return m_note is null ? demo : demo with { Note = m_note };
        }

        var maxAge = TimeSpan.FromSeconds(Math.Max(0, options.CacheSeconds));
        if (m_cached is { } fresh && now - fresh.FetchedAt < maxAge)
        {
            return fresh;
        }

        await m_refreshLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (m_cached is { } again && now - again.FetchedAt < maxAge)
            {
                return again;
            }

            var data = await FetchAsync(new SourceContext(options, now, ResolveTimeZone(options.TimeZone)), cancellationToken).ConfigureAwait(false);
            m_cached = data;
            return data;
        }
        finally
        {
            m_refreshLock.Release();
        }
    }

    private async Task<DashboardData> FetchAsync(SourceContext context, CancellationToken cancellationToken)
    {
        var enabled = m_sources.Where(s => s.IsEnabled(context.Options)).ToList();
        var changes = await Task.WhenAll(enabled.Select(source => GuardAsync(source, context, cancellationToken))).ConfigureAwait(false);

        // Apply in registration order, so the result doesn't depend on which source answered first.
        var data = DashboardData.Empty(context.Now) with { Note = m_note };
        foreach (var change in changes)
        {
            data = change?.Invoke(data) ?? data;
        }

        return data;
    }

    private async Task<Func<DashboardData, DashboardData>?> GuardAsync(IDashboardSource source, SourceContext context, CancellationToken cancellationToken)
    {
        try
        {
            return await source.FetchAsync(context, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or TaskCanceledException
            or InvalidOperationException or KeyNotFoundException or FormatException or IOException)
        {
            m_logger.LogWarning("Dashboard: source {Source} failed: {Message}", source.Name, ex.Message);
            return null;
        }
    }

    /// <summary>The IANA zone, or the container's zone when it's empty or unknown.</summary>
    public static TimeZoneInfo ResolveTimeZone(string? id) =>
        !string.IsNullOrWhiteSpace(id) && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : TimeZoneInfo.Local;
}
