# Roadmap

This document lists what gets built, in what order, and why. Each step is a GitHub Issue; the
current state of each is in [status.md](status.md).

## Version 0.2: Owned dashboards

The server draws its own screens, keeps its own history, and depends on Home Assistant only for
home state.

| Order | Work item | Why now |
| --- | --- | --- |
| 1 | [#5](https://github.com/bradreimer/trmnl-byos-aspnet/issues/5) Reorganize the repository, and adopt spec- and work-item-driven development | Every later step needs a home for its spec, ADR, and tests |
| 2 | [#6](https://github.com/bradreimer/trmnl-byos-aspnet/issues/6) One check script, and CI that blocks on it | CI let formatting failures and warnings through |
| 3 | [#7](https://github.com/bradreimer/trmnl-byos-aspnet/issues/7) Record the firmware API as a spec | The dashboards change `/api/display`; the spec guards the devices |
| 4 | [#8](https://github.com/bradreimer/trmnl-byos-aspnet/issues/8) Cards are plug-in modules behind a registry | Layouts were code; a new card meant editing two classes |
| 5 | [#9](https://github.com/bradreimer/trmnl-byos-aspnet/issues/9) Metric history on the server, with a push endpoint and weekly bars | Home Assistant keeps 10 days; the chart needs months |
| 6 | [#10](https://github.com/bradreimer/trmnl-byos-aspnet/issues/10) Weather from Open-Meteo | The weather card failed whenever Home Assistant did |
| 7 | [#11](https://github.com/bradreimer/trmnl-byos-aspnet/issues/11) Release images from version tags, and report the version | Every commit moved `latest` |

## Later

Ideas, not yet scoped. Each becomes a Feature Request first.

- A clock or calendar card, with today's events from a shared calendar.
- A layout per time of day, such as a morning and an evening layout.
- Importing old readings into a metric.
- Screens for the TRMNL X, with its larger panel.
