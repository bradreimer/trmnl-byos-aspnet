# Dashboard rendering

This document explains how one display poll becomes a 1-bit PNG, and where to change each part.
What the dashboards must do is in the [dashboards spec](../specs/dashboards.md). Why they're built
this way is in [ADR-005](../adr/ADR-005-cards-are-plug-in-modules.md) and
[ADR-006](../adr/ADR-006-rendering-is-pure.md).

## The short version

Think of a dashboard as a newspaper page. Sources are reporters: each one files one story into the
day's edition, `DashboardData`. Cards are the page's columns: each one lays out one story in its
box and never calls a reporter. A layout is the page plan: which column goes in which box.

```text
             server (side effects)                     │    dashboard library (pure)
                                                       │
 GET /api/display                                      │
   │                                                   │
   ▼                                                   │
 DashboardService ── cache 60 s ──┐                    │
   │ runs enabled sources         │                    │
   │ in parallel                  ▼                    │
   ├─ MetricsSource ──────▶ ┌──────────────┐           │
   ├─ OpenMeteoWeatherSource│              │           │
   ├─ HomeStateSource ─────▶│ DashboardData│──────────▶│ DashboardRenderer.RenderPng
   ├─ DogTaggerSource ─────▶│ (one member  │           │   header bar
   ├─ FloppySchnauzerSource▶│  per source) │           │   for each slot: card.Draw
   ├─ ServiceChecksSource ─▶│              │           │   MonochromePng.Encode
   └─ CountdownSource ─────▶└──────────────┘           │        │
                                                       │        │
 ScreenStore.AddImage ◀────────────────── 1-bit PNG ───┼────────┘
   in memory: /screens/<hash>.png
```

## Step by step

1. `FirmwareEndpoints.DisplayAsync` reads the device's headers and asks
   `DashboardService.ResolveDevice` for its layout. A device without one gets `Layouts.Setup`.
1. `DashboardService.GetDataAsync` returns cached data younger than `Dashboard:CacheSeconds`, or
   runs every source whose `IsEnabled` is true. Each source returns a function, such as
   `data => data with { Weather = info }`. The functions are applied in registration order, so
   the result doesn't depend on which source answered first. A source that throws is logged as
   `Dashboard: source <name> failed` and its member stays null.
1. `DashboardRenderer.RenderPng` clears an 800 × 480 RGBA bitmap, draws the 34-pixel header bar,
   and for each slot clips to the slot's rectangle and calls the card's `Draw`.
1. `MonochromePng.Encode` turns each pixel into black or white. Gray is compared with a 4 × 4
   Bayer matrix, so 50% gray becomes a checkerboard. It writes a grayscale PNG with a bit depth of
   1, compressed with zlib.
1. `ScreenStore.AddImage` keeps the bytes in memory under the first 16 hex digits of their
   SHA-256 hash. The same screen gives the same bytes and the same name, so the device doesn't
   redraw.

## Drawing for e-ink

- Text uses `SKFontEdging.Alias`. Anti-aliased edges would dither into noise at small sizes.
- Fills that should read as gray use `Icons.Light` or `Icons.Mid`, and the dither does the
  rest. Text is never drawn on a gray fill: the services card draws a down service as white text
  in a solid black band.
- Lines are at least 2 pixels wide. A 1-pixel gray line can vanish after dithering.
- `Chrome` holds the shared frame, title, and hint helpers, with a 2-pixel border, a 14-pixel
  corner radius, and 18 pixels of padding.

## Add a card

1. Add a class in `apps/server/src/TrmnlByos.Dashboard/Cards/` that implements `IDashboardCard`.
   Read only from `CardContext.Data`, and draw a `Chrome.Hint` when its member is null.
1. Add one line to `CardRegistry.All`.
1. Add it to a layout, built-in in `Layouts` or yours in `Dashboard:Layouts`.
1. Add its row to the cards table in the [dashboards spec](../specs/dashboards.md). The renderer
   tests already draw every registered card with empty and demo data.

If the card needs data that no source provides, add a member to `DashboardData`, a source in
`apps/server/src/TrmnlByos/Dashboard/Sources/`, and one line in `AddDashboards`.

## Make the previews

The previews in [images](images/) are drawn from `DemoData` for 2026-12-06 at 18:30 UTC in
`America/Vancouver`. To see a layout with live data, open `/dashboards/home.png` on a running
server. To see sample data, set `Dashboard__Demo=true`.

| `home` | `homelab` |
| --- | --- |
| ![Home layout](images/dashboard-home.png) | ![Home lab layout](images/dashboard-homelab.png) |

## Source

Written for [#8](https://github.com/bradreimer/trmnl-byos-aspnet/issues/8) on 2026-12-06, from the
code. Render times of 5 to 8 ms per layout were measured in a Linux container the same day.
