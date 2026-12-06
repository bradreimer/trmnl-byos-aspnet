# Running in Docker

This document shows how to run the server in Docker, either from the published image or built
from this repository, and lists every setting in `.env`. To run it on a home lab with the other
projects, see [Running on a home lab](running-on-a-home-lab.md).

## Run the published image

```bash
docker run -d --name trmnl_byos -p 2300:3000 -v trmnl-data:/data \
  --env-file .env ghcr.io/bradreimer/trmnl-byos-aspnet:latest
```

Then open `http://localhost:2300`. Point each TRMNL at `http://<this machine>:2300` in its Wi-Fi
setup portal.

## Build and run with Docker Compose

From the repository root:

```bash
cp .env.example .env        # then fill in .env
docker compose -f docker/compose.yml --env-file .env up -d --build
```

`docker/compose.yml` builds `docker/Dockerfile`, publishes port 2300, loads `.env`, and mounts the
named volume `trmnl-data` on `/data`.

## Image tags

| Tag | What it is |
| --- | --- |
| `latest` | The newest release |
| `0.2.0` | One release |
| `edge` | The newest commit on `main` |
| `sha-<commit>` | One commit on `main` |

`/health` reports the version, such as `0.2.0` or `edge-1a2b3c4`. The [release spec](../specs/release.md)
describes how tags move.

## What's in `/data`

| File | What it holds |
| --- | --- |
| `metrics.jsonl` | Metric readings, kept for 400 days. See the [metric history spec](../specs/metric-history.md). |

Without a volume on `/data`, the history is lost when the container is replaced. Drawn images
are kept in memory, not in `/data`; each poll draws a new one.

## Health check

The image checks itself every 30 seconds by running `TrmnlByos healthcheck`, which requests
`/health`. `docker ps` shows the result as `healthy` or `unhealthy`.

## Settings

Settings are environment variables, loaded from `.env`. A nested setting is written with double
underscores, so `Dashboard:Weather:Latitude` is `Dashboard__Weather__Latitude`. A list entry has
its index, as in `Dashboard__Devices__0__Id`. The server checks the dashboard settings at startup,
and stops with a message that names a wrong one.

### Container

| Variable | Example | Description |
| --- | --- | --- |
| `PORT` | `2300` | Port on the host that Compose maps to the server's port 3000. |
| `TZ` | `America/Vancouver` | Time zone of the container. |
| `TRMNL_IMAGE` | `ghcr.io/bradreimer/trmnl-byos-aspnet:latest` | Image that `compose.homelab.yml` runs. Use `:edge` to try `main`. |

### Dashboards

| Variable | Example | Description |
| --- | --- | --- |
| `Dashboard__TimeZone` | `America/Vancouver` | IANA zone for clocks, days, and weeks. Defaults to the container's zone. |
| `Dashboard__RefreshSeconds` | `300` | How long a dashboard device sleeps between polls. At least 60. |
| `Dashboard__Demo` | `true` | Draw sample data instead of calling any source. Commented out in `.env.example`. |
| `Dashboard__Devices__0__Id` | `AA:BB:CC:DD:EE:01` | The device's MAC address, from the landing page. |
| `Dashboard__Devices__0__Name` | `TRMNL-001` | Name in the header bar. |
| `Dashboard__Devices__0__Layout` | `home` | A built-in layout (`home`, `homelab`) or one of yours. |
| `Dashboard__Devices__1__Id` | `AA:BB:CC:DD:EE:02` | The second device. |
| `Dashboard__Devices__1__Name` | `TRMNL-002` | |
| `Dashboard__Devices__1__Layout` | `homelab` | |

Other dashboard settings, such as `Dashboard__CacheSeconds` and
`Dashboard__Layouts`, are described in the [dashboards spec](../specs/dashboards.md).

### Metrics

| Variable | Example | Description |
| --- | --- | --- |
| `Dashboard__Metrics__0__Id` | `commute` | ID used by cards and by `POST /api/metrics/commute`. |
| `Dashboard__Metrics__0__Label` | `Commute` | Shown on the cards. |
| `Dashboard__Metrics__0__Unit` | `min` | `s`, `min`, or `h` draws a duration. Anything else draws a number. |
| `Dashboard__Metrics__0__Entity` | `sensor.commute_time` | Optional Home Assistant entity to sample. |
| `Dashboard__Metrics__0__Bucket` | `week` | `week` or `day`. |
| `Dashboard__Metrics__0__Buckets` | `8` | Number of bars, 1 to 60. |
| `Dashboard__Metrics__0__Aggregate` | `mean` | `max`, `mean`, `last`, or `sum`. |

### Weather

| Variable | Example | Description |
| --- | --- | --- |
| `Dashboard__Weather__Latitude` | `49.2827` | Set both coordinates to turn on the weather. |
| `Dashboard__Weather__Longitude` | `-123.1207` | |
| `Dashboard__Weather__Name` | `Home` | Name on the weather card. |
| `Dashboard__Weather__TemperatureUnit` | `celsius` | `celsius` or `fahrenheit`. Places use it too. |
| `Dashboard__Weather__Places__0__Id` | `orlando` | Another place to fetch the weather for. A `weather` slot with this `Option` shows it. Lowercase letters, digits, and hyphens. |
| `Dashboard__Weather__Places__0__Name` | `Orlando` | Name on the weather card; the ID when empty. |
| `Dashboard__Weather__Places__0__Latitude` | `28.4195` | Both coordinates are required. |
| `Dashboard__Weather__Places__0__Longitude` | `-81.5812` | |

### Home Assistant

| Variable | Example | Description |
| --- | --- | --- |
| `Dashboard__HomeAssistant__BaseUrl` | `http://homeassistant:8123` | Where Home Assistant runs. |
| `Dashboard__HomeAssistant__Token` | | **Secret.** A long-lived access token. Required when the URL is set. |
| `Dashboard__HomeAssistant__Sensors__0__Entity` | `sensor.indoor_temperature` | A row on the home card. |
| `Dashboard__HomeAssistant__Sensors__0__Label` | `Indoor` | |
| `Dashboard__HomeAssistant__Sensors__0__Icon` | `thermometer` | `thermometer`, `droplet`, `door`, or `dot`. |
| `Dashboard__HomeAssistant__Sensors__1__Entity` | `sensor.indoor_humidity` | |
| `Dashboard__HomeAssistant__Sensors__1__Label` | `Indoor humidity` | |
| `Dashboard__HomeAssistant__Sensors__1__Icon` | `droplet` | |
| `Dashboard__HomeAssistant__Sensors__2__Entity` | `sensor.outdoor_temperature` | |
| `Dashboard__HomeAssistant__Sensors__2__Label` | `Outdoor` | |
| `Dashboard__HomeAssistant__Sensors__2__Icon` | `thermometer` | |
| `Dashboard__HomeAssistant__ActivityEntity` | `binary_sensor.front_door` | Its last change shows as "58 min ago". |
| `Dashboard__HomeAssistant__ActivityLabel` | `Front door` | |

### Countdown

The `countdown` card counts down to a date kept in Home Assistant, such as an `input_datetime`
with a date only. It needs the Home Assistant settings above.

| Variable | Example | Description |
| --- | --- | --- |
| `Dashboard__Countdown__Title` | `Walt Disney World` | Title of the card. |
| `Dashboard__Countdown__Entity` | `input_datetime.trip_start` | Its state, `yyyy-MM-dd`, is the date. Turns the countdown on. |
| `Dashboard__Countdown__StartEntity` | `input_datetime.countdown_start` | Optional. When the wait began; draws the progress bar. |

### Other projects

| Variable | Example | Description |
| --- | --- | --- |
| `Dashboard__DogTaggerUrl` | `http://dog-tagger:8000` | immich-dog-tagger backend, for the pack card. |
| `Dashboard__FloppySchnauzerUrl` | `http://floppy-schnauzer:8080` | Floppy Schnauzer, for the scores card. |
| `Dashboard__Services__0__Name` | `Immich` | A row on the services card. |
| `Dashboard__Services__0__Url` | `http://immich_server:2283/api/server/ping` | Up when it answers 2xx within 3 seconds. |
| `Dashboard__Services__1__Name` | `Home Assistant` | |
| `Dashboard__Services__1__Url` | `http://homeassistant:8123/manifest.json` | |
| `Dashboard__Services__2__Name` | `Fibotrail` | |
| `Dashboard__Services__2__Url` | `http://fibotrail:8080/healthz` | |
| `Dashboard__Services__3__Name` | `Dog Tagger` | |
| `Dashboard__Services__3__Url` | `http://dog-tagger:8000/health` | |
| `Dashboard__Services__4__Name` | `Floppy Schnauzer` | |
| `Dashboard__Services__4__Url` | `http://floppy-schnauzer:8080/api/health` | |
| `Dashboard__Services__5__Name` | `Doorbell compliments` | |
| `Dashboard__Services__5__Url` | `http://doorbell-compliment:8080/docs` | |

## Source

Written for [#5](https://github.com/bradreimer/trmnl-byos-aspnet/issues/5) on 2026-12-06, from
`docker/`, `.env.example`, and the server code. It replaces the Docker guides that were in the
repository root.
