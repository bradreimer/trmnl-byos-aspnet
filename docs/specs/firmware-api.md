# Firmware API

Tracking issue: [#7](https://github.com/bradreimer/trmnl-byos-aspnet/issues/7).

## Purpose

This spec records the endpoints the TRMNL firmware calls and the images it fetches, so that a
change to the server can't silently break a device on the wall. It
follows the BYOS API reference in
[usetrmnl/byos_hanami](https://github.com/usetrmnl/byos_hanami/blob/main/doc/api.adoc). The
request and response types are in `apps/server/src/TrmnlByos/Models/`.

The contract was last checked on 2026-12-06 against the firmware source,
[usetrmnl/trmnl-firmware](https://github.com/usetrmnl/trmnl-firmware) v1.8.20: the headers in
`lib/trmnl/src/api-client/request_headers.cpp` and the parsers in
`lib/trmnl/src/parse_response_api_*.cpp`. The header names and `status` fields have been the same
since v1.5.0. Check again when the devices update their firmware.

## User story

As the owner of a TRMNL, I want the server to answer the firmware exactly as the BYOS reference
describes, so that my device sets itself up, wakes on time, and shows the right image.

## Goals

- Every endpoint the firmware calls answers with the JSON shape the reference describes.
- Header and JSON field names match what the firmware sends and reads, letter for letter.
- Every device gets an image the server draws. A device that isn't mapped to a layout gets the
  setup screen, which shows its ID.

## Non-goals

- Firmware updates. `/api/display` always answers `update_firmware: false`.
- Authentication. Devices and the server share a home network
  ([ADR-002](../adr/ADR-002-one-container-devices-on-plain-http.md)).
- Devices other than the 800 × 480 TRMNL OG.

## Requirements

### Headers the firmware sends

| Header | Example | Used for |
| --- | --- | --- |
| `ID` | `AA:BB:CC:DD:EE:01` | The device: its MAC address. The server uses it in uppercase. |
| `Model`, `FW-Version` | `og`, `1.8.20` | Shown on the landing page. |
| `Battery-Voltage` | `3.92` | The battery in the header bar and on the landing page. |
| `RSSI` | `-61` | Wi-Fi signal, on the landing page. |

The firmware sends more headers that the server ignores, such as `Refresh-Rate`, `Access-Token`, `Width`,
`Height`, `Update-Source`, and `Wake-Time`. Header names are matched without regard to case.

### `GET /api/setup`

- Records the device, and answers 200 with `status` (200), `api_key` and `friendly_id` (both the
  device ID in uppercase), `image_url` (empty), and `message`.
- The firmware reads `status` from the body, not the HTTP code, and treats any value but 200 as a
  failed setup. An empty `image_url` makes it draw its own setup screen, with `friendly_id` and
  `message`.

### `GET /api/display`

- Answers 200 with `status` (0, which the firmware reads as success), `filename`, `image_url`,
  `image_url_timeout` (0), `refresh_rate`, `reset_firmware` (false), `special_function`
  (`none`), `update_firmware` (false), and `firmware_url` and `firmware_version` (both empty,
  because the firmware reads them only when `update_firmware` is true).
- The server draws the device's layout, or the setup layout when the device isn't in
  `Dashboard:Devices`, and answers with that image and `refresh_rate` = `Dashboard:RefreshSeconds`,
  at least 60. The device's own `Refresh-Rate` isn't used. See the
  [dashboards spec](dashboards.md).
- `image_url` is absolute, built from the request's scheme and host, which respect
  `X-Forwarded-*` headers.
- `filename` is the first 16 hex digits of the image's SHA-256 hash, then `.png`: 20 characters.
  It changes exactly when the image does. The firmware caches images by this name and shortens
  names over 31 characters, so the name is kept short enough to use as it is.

### `POST /api/log`

- The body is `{ "logs": [ ... ] }`, each entry as `LogEntry` lists. The server writes one log
  line per entry and answers 204, which the firmware accepts, as it does 200.

### `GET /screens/{name}.png`

- Serves an image drawn for a device, or answers 404.
- Images are kept in memory, not on disk. Each device keeps its last 2, so the image named in
  the last `/api/display` answer is always there. An image another device still holds is kept.
  After a restart, the next poll draws a new one.

### Health

- `GET /health` answers `{ "status": "ok", "service": "trmnl-byod-dotnet", "version": "..." }`.
  The version is described in the [release spec](release.md).

## Acceptance criteria

- The integration tests in `TrmnlWorkflowTests` and `TrmnlDashboardTests` cover each endpoint and
  pass.
- The same drawing keeps the same file name.
- A third image drops the device's oldest one, unless another device holds it.
- A mapped device gets its layout; an unmapped device gets the setup screen. Both are 1-bit PNGs
  with the dashboard refresh rate.

## Open questions

- The reference lets `/api/display` request a firmware update. Should the server ever serve
  firmware? Not planned.
