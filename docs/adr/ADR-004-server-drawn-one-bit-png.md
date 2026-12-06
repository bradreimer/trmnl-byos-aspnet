# ADR-004: The server draws each screen as a 1-bit PNG

## Status

Accepted

## Context

The TRMNL OG panel is 800 × 480 pixels, black and white. The firmware downloads the image that
`/api/display` names, and redraws only when the file name changes. Until December 2026 the server
only showed images that something else uploaded.

## Decision

- For a device mapped in `Dashboard:Devices`, `/api/display` draws its layout, encodes it as a 1-bit
  grayscale PNG, and stores it like an upload, named by its SHA-256 hash.
- Gray areas are dithered with a 4 × 4 Bayer matrix. Text is drawn without anti-aliasing, so it
  stays sharp after the image is reduced to 1 bit.
- The device sleeps for `Dashboard:RefreshSeconds` (300 by default) between polls.

## Alternatives considered

- **Push images on a schedule from Home Assistant.** That was the old setup. It needs a second
  system to render, and the screen is only as fresh as the last push.
- **8-bit grayscale PNGs.** Simpler to write, but about 8 times larger, and the panel shows only
  black and white anyway.

## Consequences

- The same data gives the same bytes, so the file name changes only when the screen does, and an
  unchanged screen costs the device no redraw.
- A built-in layout with sample data is about 6 KB.
