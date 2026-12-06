# ADR-006: Rendering is pure, in its own project

## Status

Accepted

## Context

Floppy Schnauzer's ADR-004 made the game rules pure functions over plain data, and its tests
became fast and exact. The dashboard renderer here had the same chance: drawing needs data and a
time, not HTTP or files.

## Decision

- `apps/server/src/TrmnlByos.Dashboard` holds the data types, the math, the cards, the layouts, the
  renderer, and the PNG encoder. It has no ASP.NET Core reference, no HTTP, no file access, and no
  clock: the time comes in `RenderContext`.
- `DashboardRenderer.RenderPng(layout, data, context)` is a pure function: the same arguments give
  the same bytes.
- The server project holds everything with side effects: sources, the metric store, the cache, and
  the endpoints.
- `TrmnlByos.Dashboard.Tests` renders every card with empty and full data, without a server.

## Alternatives considered

- **Keep the renderer in the server project.** One project fewer, but tests would need the web
  host, and nothing would stop a card from making a call.

## Consequences

- Renderer tests run in milliseconds and need no network.
- Preview images for the docs come from `DemoData`, through the same function.
