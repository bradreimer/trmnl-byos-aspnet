# ADR-001: C# and ASP.NET Core for the server, SkiaSharp for drawing

## Status

Accepted

## Context

The server started in 2025 as an ASP.NET Core minimal API that implements the TRMNL BYOS firmware
endpoints. In December 2026 it began drawing its own dashboards
([#8](https://github.com/bradreimer/trmnl-byos-aspnet/issues/8)), which needs text, shapes, and
fonts on an 800 × 480 canvas, and a 1-bit PNG for the e-ink panel. The maintainer's other server
projects, Floppy Schnauzer and fibotrail, also use .NET.

## Decision

- The server is C# on .NET 10, an ASP.NET Core minimal API, in `apps/server`.
- Drawing uses SkiaSharp with the `NativeAssets.Linux.NoDependencies` package, so the image needs
  no system font or graphics library.
- Text uses the Inter font, embedded in the dashboard library under the SIL Open Font License.
- The 1-bit PNG is written by our own encoder, `MonochromePng`, because SkiaSharp can't write a
  1-bit grayscale PNG.
- Tests use MSTest.

## Alternatives considered

- **A headless browser that screenshots HTML.** Layout would be HTML and CSS, but the image would
  grow by about 300 MB, and each render would start a browser.
- **ImageSharp.** A managed library with no native code. Set aside because its license changed to a
  split license in version 3, and SkiaSharp's text shaping is better for small sizes.
- **Drawing on the device with the TRMNL plugin system.** Needs the TRMNL cloud, which BYOS exists
  to avoid.

## Consequences

- The image carries the native Skia library for its architecture, about 12 MB.
- Rendering is fast (5 to 8 ms for a built-in layout, measured in a Linux container on
  2026-12-06), so the server draws on each poll.
- Anyone who changes the server needs the .NET 10 SDK; `apps/server/global.json` pins it.
