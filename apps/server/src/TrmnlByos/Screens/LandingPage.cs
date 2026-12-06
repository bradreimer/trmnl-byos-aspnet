// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;
using System.Net;
using System.Text;
using TrmnlByos.Dashboard;
using TrmnlByos.Models;

namespace TrmnlByos.Screens;

/// <summary>
/// The HTML page at <c>/</c>: service details, the planned screen of each mapped device, a preview
/// of every layout, and the devices seen so far.
/// </summary>
internal static class LandingPage
{
    public static string Build(IReadOnlyCollection<ScreenInfo> activeScreens, DateTimeOffset startedAtUtc, DateTimeOffset nowUtc, string version, IReadOnlyCollection<PlannedScreen> plannedScreens, IEnumerable<string> layoutIds)
    {
        var uptime = nowUtc - startedAtUtc;
        var sb = new StringBuilder();

        sb.Append("""
    <!doctype html>
    <html lang="en">
    <head>
      <meta charset="utf-8" />
      <meta name="viewport" content="width=device-width,initial-scale=1" />
      <title>TRMNL BYOS Service</title>
      <style>
        :root{color-scheme:light dark;--bg:#0b1020;--panel:#141b34;--panel2:#1b2547;--text:#e8ecff;--sub:#9fb0e3;--accent:#6aa8ff;--line:#2d3a67}
        *{box-sizing:border-box} body{margin:0;font-family:Inter,Segoe UI,system-ui,-apple-system,sans-serif;background:radial-gradient(circle at top,#1a2450 0,#0b1020 45%,#070b17 100%);color:var(--text)}
        main{max-width:1100px;margin:0 auto;padding:24px 18px 48px}
        h1{margin:0 0 8px;font-size:1.8rem} h2{margin:0 0 12px;font-size:1.15rem} h3{margin:0 0 8px;font-size:1rem}
        .subtitle{color:var(--sub);margin:0 0 20px}
        .grid{display:grid;gap:14px;grid-template-columns:repeat(auto-fit,minmax(260px,1fr))}
        .card{background:linear-gradient(180deg,var(--panel),var(--panel2));border:1px solid var(--line);border-radius:12px;padding:14px}
        .meta{display:grid;grid-template-columns:max-content 1fr;gap:6px 12px;font-size:.92rem}
        .k{color:var(--sub)} .v{word-break:break-word}
        .links a{color:var(--accent);text-decoration:none} .links a:hover{text-decoration:underline}
        .device-list{display:grid;gap:12px}
        .empty{color:var(--sub);padding:8px 2px}
        .screen{margin-top:10px}
        .screen img{max-width:100%;height:auto;display:block;border-radius:8px;border:1px solid var(--line);background:#000}
        code{background:#0f1630;padding:2px 6px;border-radius:6px}
      </style>
    </head>
    <body>
      <main>
        <h1>TRMNL BYOS Server</h1>
        <p class="subtitle">Self-hosted firmware-compatible endpoint for TRMNL devices.</p>
        <section class="grid">
          <article class="card">
            <h2>About TRMNL BYOS</h2>
            <div class="links meta">
              <div class="k">Website</div><div class="v"><a href="https://usetrmnl.com/" target="_blank" rel="noopener noreferrer">usetrmnl.com</a></div>
              <div class="k">Docs</div><div class="v"><a href="https://docs.usetrmnl.com/" target="_blank" rel="noopener noreferrer">docs.usetrmnl.com</a></div>
              <div class="k">BYOS API spec</div><div class="v"><a href="https://github.com/usetrmnl/byos_hanami/blob/main/doc/api.adoc" target="_blank" rel="noopener noreferrer">GitHub API reference</a></div>
              <div class="k">This project</div><div class="v"><a href="https://github.com/bradreimer/trmnl-byos-aspnet" target="_blank" rel="noopener noreferrer">bradreimer/trmnl-byos-aspnet</a></div>
            </div>
          </article>
          <article class="card">
            <h2>Service details</h2>
            <div class="meta">
              <div class="k">Service</div><div class="v">trmnl-byod-dotnet</div>
              <div class="k">Version</div><div class="v">
    """);
        sb.Append(WebUtility.HtmlEncode(version));
        sb.Append("""
    </div>
              <div class="k">Started (UTC)</div><div class="v">
    """);
        sb.Append(WebUtility.HtmlEncode(startedAtUtc.ToString("u", CultureInfo.InvariantCulture)));
        sb.Append("""
    </div>
              <div class="k">Uptime</div><div class="v">
    """);
        sb.Append(WebUtility.HtmlEncode($"{(int)uptime.TotalDays}d {uptime.Hours}h {uptime.Minutes}m {uptime.Seconds}s"));
        sb.Append("""
    </div>
              <div class="k">Active devices</div><div class="v">
    """);
        sb.Append(activeScreens.Count.ToString(CultureInfo.InvariantCulture));
        sb.Append("""
    </div>
            </div>
          </article>
        </section>

    """);
        AppendPlannedScreens(sb, plannedScreens, activeScreens, nowUtc);
        AppendLayouts(sb, layoutIds);
        sb.Append("""
        <section class="card" style="margin-top:14px">
          <h2>Active TRMNL devices</h2>
          <div class="device-list">
    """);

        foreach (var screen in activeScreens.OrderByDescending(s => s.LastSeen))
        {
            sb.Append("""
            <article class="card">
              <h3>
    """);
            sb.Append(WebUtility.HtmlEncode(screen.Name ?? screen.Id));
            sb.Append("</h3>\n              <div class=\"meta\">\n");
            AppendRow(sb, "Device ID", $"<code>{WebUtility.HtmlEncode(screen.Id)}</code>");
            AppendRow(sb, "Model", WebUtility.HtmlEncode(screen.Model ?? "unknown"));
            AppendRow(sb, "Firmware", WebUtility.HtmlEncode(screen.Firmware ?? "unknown"));
            AppendRow(sb, "Shows", WebUtility.HtmlEncode(screen.Layout is null or "setup" ? "the setup screen" : $"the {screen.Layout} dashboard"));
            AppendRow(sb, "Battery", WebUtility.HtmlEncode(screen.BatteryVoltage is { } volts
                ? $"{volts:0.00} V ({DashboardMath.BatteryPercent(volts)}%)" + (screen.WifiRssi is { } rssi ? $" · Wi-Fi {rssi} dBm" : "")
                : "unknown"));
            AppendRow(sb, "Last seen (UTC)", WebUtility.HtmlEncode($"{screen.LastSeen.ToString("u", CultureInfo.InvariantCulture)} ({DashboardMath.FormatAgo(screen.LastSeen, nowUtc)})"));
            sb.Append("              </div>\n");

            if (screen.ImagePath is { } imagePath)
            {
                sb.Append(CultureInfo.InvariantCulture, $"""
              <div class="screen">
                <img loading="lazy" alt="The latest screen drawn for {WebUtility.HtmlEncode(screen.Id)}" src="{WebUtility.HtmlEncode(imagePath)}" />
              </div>

    """);
            }

            sb.Append("""
            </article>
    """);
        }

        if (activeScreens.Count == 0)
        {
            sb.Append("""
            <p class="empty">No active devices have checked in yet.</p>
    """);
        }

        sb.Append("""
          </div>
        </section>
      </main>
    </body>
    </html>
    """);

        return sb.ToString();
    }

    // Each mapped device's screen, drawn with its own header name, before or after it first polls.
    private static void AppendPlannedScreens(StringBuilder sb, IReadOnlyCollection<PlannedScreen> plannedScreens, IReadOnlyCollection<ScreenInfo> activeScreens, DateTimeOffset nowUtc)
    {
        sb.Append("""
        <section class="card" style="margin-top:14px">
          <h2>Planned screens</h2>
          <div class="device-list">

    """);

        foreach (var planned in plannedScreens)
        {
            var seen = activeScreens.FirstOrDefault(s => string.Equals(s.Id, planned.Id, StringComparison.OrdinalIgnoreCase));
            sb.Append(CultureInfo.InvariantCulture, $"""
            <article class="card">
              <h3>{WebUtility.HtmlEncode(planned.Name)}</h3>
              <div class="meta">

    """);
            AppendRow(sb, "Device ID", $"<code>{WebUtility.HtmlEncode(planned.Id)}</code>");
            AppendRow(sb, "Layout", WebUtility.HtmlEncode(planned.Layout));
            AppendRow(sb, "Last seen (UTC)", WebUtility.HtmlEncode(seen is null
                ? "not seen yet"
                : $"{seen.LastSeen.ToString("u", CultureInfo.InvariantCulture)} ({DashboardMath.FormatAgo(seen.LastSeen, nowUtc)})"));
            sb.Append(CultureInfo.InvariantCulture, $"""
              </div>
              <div class="screen">
                <img loading="lazy" alt="The planned screen for {WebUtility.HtmlEncode(planned.Id)}" src="{PreviewUrl(planned.Layout, planned.Name)}" />
              </div>
            </article>

    """);
        }

        if (plannedScreens.Count == 0)
        {
            sb.Append("""
            <p class="empty">No devices are mapped yet. Set <code>Dashboard__Devices__0__Id</code> and <code>Dashboard__Devices__0__Layout</code> to plan one.</p>

    """);
        }

        sb.Append("""
          </div>
        </section>

    """);
    }

    // A preview of every layout, built-in and configured.
    private static void AppendLayouts(StringBuilder sb, IEnumerable<string> layoutIds)
    {
        sb.Append("""
        <section class="card" style="margin-top:14px">
          <h2>Layouts</h2>
          <div class="grid">

    """);

        foreach (var id in layoutIds)
        {
            var url = PreviewUrl(id, null);
            sb.Append(CultureInfo.InvariantCulture, $"""
            <article class="card links">
              <h3><a href="{url}">{WebUtility.HtmlEncode(id)}</a></h3>
              <div class="screen">
                <img loading="lazy" alt="A preview of the {WebUtility.HtmlEncode(id)} layout" src="{url}" />
              </div>
            </article>

    """);
        }

        sb.Append("""
          </div>
        </section>

    """);
    }

    // The preview URL for a layout, HTML-encoded for an attribute. A device name sets the header text.
    private static string PreviewUrl(string layout, string? deviceName)
    {
        var url = $"/dashboards/{Uri.EscapeDataString(layout)}.png";
        if (deviceName is not null)
        {
            url += $"?device={Uri.EscapeDataString(deviceName)}";
        }

        return WebUtility.HtmlEncode(url);
    }

    // One label and value in a device's grid. The value is already HTML-encoded.
    private static void AppendRow(StringBuilder sb, string label, string value) =>
        sb.Append(CultureInfo.InvariantCulture, $"                <div class=\"k\">{label}</div><div class=\"v\">{value}</div>\n");
}
