# Firmware API

Tracking issue: [#7](https://github.com/bradreimer/trmnl-byos-aspnet/issues/7).

## Purpose

This spec records the endpoints the TRMNL firmware calls, and the upload endpoints for devices that
show pushed images, so that a change to the server can't silently break a device on the wall. It
follows the BYOS API reference in
[usetrmnl/byos_hanami](https://github.com/usetrmnl/byos_hanami/blob/main/doc/api.adoc). The
request and response types are in `apps/server/src/TrmnlByos/Models/`.

## User story

As the owner of a TRMNL, I want the server to answer the firmware exactly as the BYOS reference
describes, so that my device sets itself up, wakes on time, and shows the right image.

## Goals

- Every endpoint the firmware calls answers with the JSON shape the reference describes.
- JSON field names never change without a new version of the endpoint.
- A device that isn't mapped to a dashboard keeps the upload flow.

## Non-goals

- Firmware updates. `/api/display` always answers `update_firmware: false`.
- Authentication. Devices and the server share a home network
  ([ADR-002](../adr/ADR-002-one-container-devices-on-plain-http.md)).
- Devices other than the 800 × 480 TRMNL OG.

## Requirements

### Headers the firmware sends

| Header | Example | Used for |
| --- | --- | --- |
| `ID` | `AA:BB:CC:DD:EE:01` | The device. The server stores it in lowercase. |
| `REFRESH_RATE` | `900` | The device's current sleep, in seconds. |
| `MODEL`, `FIRMWARE` | `og`, `1.6.2` | Shown on the landing page. |
| `Battery-Voltage` or `BATTERY_VOLTAGE` | `3.92` | The battery in the header bar and on the landing page. |
| `RSSI` | `-61` | Wi-Fi signal, on the landing page. |

### `GET /api/setup`

- Records the device, and answers 200 with `api_key` (the device ID), `friendly_id` (the ID in
  uppercase), `image_url`, and `message`.

### `GET /api/display`

- Answers 200 with `filename`, `firmware_url`, `firmware_version`, `image_url`,
  `image_url_timeout` (0), `refresh_rate`, `reset_firmware` (false), `special_function`
  (`none`), and `update_firmware` (false).
- `image_url` and `firmware_url` are absolute, built from the request's scheme and host, which
  respect `X-Forwarded-*` headers.
- For a device mapped to a dashboard, the server draws the layout, stores it like an upload, and
  answers with that image and `refresh_rate` = `Dashboard:RefreshSeconds`, at least 60. See the
  [dashboards spec](dashboards.md).
- For any other device, the server answers with the device's latest upload, or
  `/screens/{id}.jpg` when there's none, and echoes `REFRESH_RATE`, or 100 when it's missing.
- `filename` is the image's file name, which is its SHA-256 hash, so it changes exactly when the
  image does.

### `POST /api/log` and `POST /api/logs`

- The body is `{ "logs": [ ... ] }`, each entry as `LogEntry` lists. The server writes one log
  line per entry and answers 204. `/api/logs` is an alias for older firmware.

### Uploads

- `POST /api/screens/{id}/image` takes the image as the body, with an `image/*` content type, or
  answers 400. A body over `Uploads:MaxImageBytes` (10 MB) answers 413.
- The image is saved as `/data/{sha256}.png` or `.jpg`, and the answer is `{ "id", "path" }`.
- Each device keeps its last `Uploads:MaxImagesPerDevice` (10) images. An older file is deleted
  unless another device still uses it.
- `GET /screens/{name}.png` and `.jpg` serve a stored image, or answer 404.

### Health

- `GET /health` answers `{ "status": "ok", "service": "trmnl-byod-dotnet", "version": "..." }`.
  The version is described in the [release spec](release.md).

## Acceptance criteria

- The integration tests in `TrmnlWorkflowTests` and `TrmnlDashboardTests` cover each endpoint and
  pass.
- A re-upload of the same bytes keeps the same file name.
- An eleventh upload deletes the device's oldest image, unless another device uses it.
- A mapped device gets a 1-bit PNG and the dashboard refresh rate. An unmapped device gets its
  upload and its own refresh rate.

## Open questions

- The reference lets `/api/display` request a firmware update. Should the server ever serve
  firmware? Not planned.
