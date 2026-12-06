# Current status

## Current milestone

Version 0.2, **Owned dashboards**: see the [roadmap](roadmap.md). It is released as `v0.2.0`,
tagged on 2026-12-06 on commit `f3c8543`, with every roadmap work item plus [#13](https://github.com/bradreimer/trmnl-byos-aspnet/issues/13), [#14](https://github.com/bradreimer/trmnl-byos-aspnet/issues/14), and
[#16](https://github.com/bradreimer/trmnl-byos-aspnet/issues/16). The
release workflow publishes the images `0.2.0` and `latest`.

**Not checked on a real device yet:** the dashboards were checked as PNGs, at
`/dashboards/home.png` and `/dashboards/homelab.png`, not on a TRMNL panel.

## Completed

- [#5](https://github.com/bradreimer/trmnl-byos-aspnet/issues/5) The code moved to `apps/server` (`src/TrmnlByos`, `src/TrmnlByos.Dashboard`, and a
  test project for each), `docker/`, and `scripts/`. The docs folder, eight ADRs, six specs,
  three knowledge documents, the issue templates, and the organization tests in
  `tests/organization/` were added. Five Docker guides in the root were replaced by
  [Running in Docker](knowledge/running-in-docker.md).
- [#6](https://github.com/bradreimer/trmnl-byos-aspnet/issues/6) `./scripts/check.sh` runs the organization tests, `dotnet format`, the build with
  warnings as errors, and the tests, and CI runs it. Every C# file has the MIT header (IDE0073).
- [#7](https://github.com/bradreimer/trmnl-byos-aspnet/issues/7) The [firmware API spec](specs/firmware-api.md) records the headers, endpoints, and
  JSON shapes, and the existing workflow tests cover it.
- [#8](https://github.com/bradreimer/trmnl-byos-aspnet/issues/8) Seven cards are listed in `CardRegistry`, layouts are data, and `Dashboard:Layouts`
  adds your own. Six sources fill `DashboardData` in parallel. Settings are checked at startup.
  Renderer tests draw every card with empty and demo data.
- [#9](https://github.com/bradreimer/trmnl-byos-aspnet/issues/9) Metrics are declared in `Dashboard:Metrics`, pushed with
  `POST /api/metrics/{id}` or sampled from Home Assistant, and kept in `/data/metrics.jsonl` for
  400 days. Bars are by day or ISO week.
- [#10](https://github.com/bradreimer/trmnl-byos-aspnet/issues/10) The weather comes from Open-Meteo. The parser is tested against a sample in the
  documented shape, because the build environment can't reach the API.
- [#11](https://github.com/bradreimer/trmnl-byos-aspnet/issues/11) Merges to `main` push `edge`; a `v*.*.*` tag on a commit that passed CI pushes that
  version and `latest`, for amd64 and arm64. `/health` reports the version, and the image checks
  its own health.
- [#12](https://github.com/bradreimer/trmnl-byos-aspnet/issues/12) Removed what nothing used: Swagger, coverlet,
  `Dashboard:DefaultLayout`, `Metrics:Path`, `GET /api/dashboard/cards`, card descriptions,
  `ScreenInfo.Description`, `TEST_DATA_DIR`, and the two deploy scripts. Only the firmware
  contract stays stable.
- [#13](https://github.com/bradreimer/trmnl-byos-aspnet/issues/13) The firmware contract was checked against firmware v1.8.20.
  Setup now sends `status: 200`, which the firmware requires, and the server reads the firmware's
  own header names, `Refresh-Rate` and `FW-Version`.
- [#14](https://github.com/bradreimer/trmnl-byos-aspnet/issues/14) Every screen is drawn by the server. Uploads are gone; a
  device that isn't mapped shows its ID. Images live in memory, so `/data` holds only
  `metrics.jsonl`.
- [#16](https://github.com/bradreimer/trmnl-byos-aspnet/issues/16) The landing page shows the planned screen of every mapped device, before
  it first polls, and a preview of every layout.

## In progress

- [#25](https://github.com/bradreimer/trmnl-byos-aspnet/issues/25) The `countdown` card counts down to a date in Home Assistant, with the
  share of the wait and the next milestone. `Dashboard:Weather:Places` adds weather locations,
  and a `weather` slot's option picks one. Checked as PNGs with live Home Assistant data and with
  demo data; not on a panel yet.

## Next

These need the maintainer:

- Check that the release workflow for `v0.2.0` passed, and that `/health` on the home server
  reports `0.2.0` after the pull and restart.
- On the home server, move from `trmnl.env` to `.env`, as
  [Running on a home lab](knowledge/running-on-a-home-lab.md#move-from-the-2025-setup) describes,
  and check both devices.
- Start the server with `docker/compose.homelab.yml`. To keep the second device's old layout
  name and card title, define that layout in `.env`, as
  [Running on a home lab](knowledge/running-on-a-home-lab.md#use-your-own-layout-name-and-title)
  describes. The server refuses to start with an unknown layout.
- Check one live Open-Meteo answer against the parser, from the home server:
  `curl -s http://<server>:2300/dashboards/home.png -o home.png`.
