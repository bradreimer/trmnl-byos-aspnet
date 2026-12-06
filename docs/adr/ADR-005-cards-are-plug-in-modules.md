# ADR-005: Dashboard cards and data sources are plug-in modules behind a registry

## Status

Accepted

## Context

The first dashboards ([#8](https://github.com/bradreimer/trmnl-byos-aspnet/issues/8)) were two
fixed layouts in one renderer class, and one data service that called every source. Adding a card
meant editing both. fibotrail's ADR-022 and immich-dog-tagger's ADR-005 solved the same problem
with one interface, one explicit registry, and one shared input.

## Decision

- A card implements `IDashboardCard`: an ID, a description, and `Draw(CardContext)`. Cards are
  listed in `CardRegistry.All`, in the dashboard library. Adding a card is one class and one line.
- A layout is data: an ID and a list of slots, each a card ID, a rectangle, and an optional
  option, such as the metric ID. Built-in layouts are in `Layouts`, and `Dashboard:Layouts` adds
  your own. `Layouts.Validate` rejects unknown cards and slots that don't fit.
- A data source implements `IDashboardSource` and fills one member of `DashboardData`. Sources are
  listed in `AddDashboards`. They run in parallel, and a source that fails leaves its member null.
- A card that finds its member null draws a hint, such as "Set Dashboard:Weather", and never made-up
  numbers.

## Alternatives considered

- **Discover cards by reflection.** Less typing, but the list of cards would be implicit, and a
  removed card would fail silently.
- **Layouts in HTML templates.** Flexible, but needs a browser to render
  ([ADR-001](ADR-001-technology-stack.md)).

## Consequences

- `GET /api/dashboard/cards` lists the cards from the registry, so the docs and the server agree.
- A layout can mix cards from any source, such as the weather beside the pack.
- Cards can't call services. Anything a card needs must first be a member of `DashboardData`.
