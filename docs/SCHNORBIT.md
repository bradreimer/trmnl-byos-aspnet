# Run the dashboards on Schnorbit

This guide shows you how to run the TRMNL BYOS server on Schnorbit so that your TRMNL devices show
server-rendered dashboards. The server pulls data from Home Assistant and from your other Schnorbit
projects, draws an 800 × 480 image, and converts it to a 1-bit PNG for the e-ink panel.

| Layout | What it shows | Preview |
| --- | --- | --- |
| `home` | A big timer with a 24-hour trend, a daily bar chart, the weather and forecast, and home sensors | ![Home layout](images/dashboard-home.png) |
| `schnorbit` | Health of your Schnorbit services, your named pets from immich-dog-tagger, and this week's Floppy Schnauzer leaders | ![Schnorbit layout](images/dashboard-schnorbit.png) |

## How it works

Think of the server as a print shop. Each time a TRMNL wakes up, it asks for its page. The server
collects the latest numbers, prints a fresh page, and hands back its address.

```text
TRMNL ──GET /api/display──▶ trmnl-byos ──▶ Home Assistant  (sensors, weather, door)
                               │        ├─▶ dog-tagger      (/metrics)
                               │        ├─▶ floppy-schnauzer (/api/scores/top)
                               │        └─▶ health checks   (Immich, Fibotrail, ...)
                               ▼
                    800×480 drawing ─▶ dithered 1-bit PNG ─▶ /data/<hash>.png
```

The server reuses fetched data for 60 seconds, so two devices that wake up together cause one round
of calls. A device that isn't listed in the settings keeps the original upload flow.

## Prerequisites

- Docker and Docker Compose 2 on Schnorbit
- The Traefik `proxy` network and the Immich `immich_default` network. Run `docker network ls` to
  check their names.
- A Home Assistant long-lived access token. In Home Assistant, open your profile, select
  **Security**, and then create a token under **Long-lived access tokens**.

## Deploy

1. Clone this repository on Schnorbit and go to its folder.

1. Copy the example settings, and then open the copy.

   ```bash
   cp trmnl.env.example trmnl.env
   ```

1. In `trmnl.env`, set these values:

   - `Dashboard__HomeAssistant__Token`: your Home Assistant token.
   - `Dashboard__Devices__0__Id` and `Dashboard__Devices__1__Id`: the MAC address of each TRMNL. The
     landing page at `http://schnorbit:2300` lists the ID of every device that has checked in.
   - The entity IDs, such as `weather.home` and `sensor.indoor_temperature`, so they match your Home
     Assistant. The Schrody sensors appear as *Indoor Temperature*, *Indoor Humidity*, and
     *Outdoor Temperature*.

1. Start the server.

   ```bash
   docker compose -f docker-compose.yml -f docker-compose.schnorbit.yml up -d --build
   ```

1. Check the previews in a browser:

   - `http://schnorbit:2300/dashboards/home.png`
   - `http://schnorbit:2300/dashboards/schnorbit.png`

1. Point each TRMNL at `http://<schnorbit-ip>:2300` in its Wi-Fi setup portal.

> [!NOTE]
> Devices poll over plain HTTP on port 2300. The ESP32 firmware may not trust the certificate that
> Traefik serves for `*.schnorbit.home.arpa`, so keep the port published even if you add the
> Traefik route below.

## Add a Traefik route (optional)

To open the landing page at `https://trmnl.schnorbit.home.arpa`, add a dynamic file such as
`/tank/apps/traefik/dynamic/traefik-trmnl.yml`:

```yaml
http:
  routers:
    trmnl:
      rule: "Host(`trmnl.schnorbit.home.arpa`)"
      entryPoints:
        - websecure
      service: trmnl
      tls: {}
      middlewares:
        - secure-headers@file

  services:
    trmnl:
      loadBalancer:
        servers:
          - url: "http://trmnl_byos:3000"
```

## Show doorbell compliments

The doorbell compliment service returns a compliment for each visitor. Send it to the dashboards
with a Home Assistant automation. The newest message appears on both layouts for 12 hours.

1. Add a REST command to `configuration.yaml`:

   ```yaml
   rest_command:
     trmnl_note:
       url: "http://<schnorbit-ip>:2300/api/dashboard/note"
       method: post
       content_type: "application/json"
       payload: '{"title": "Doorbell", "text": {{ text | tojson }}}'
   ```

1. In the automation that calls the compliment service, add an action that passes its
   `compliment` value to `rest_command.trmnl_note` as `text`.

To test it without the doorbell, run:

```bash
curl -X POST http://schnorbit:2300/api/dashboard/note \
  -H "Content-Type: application/json" \
  -d '{"title":"Doorbell","text":"That scarf is a whole mood."}'
```

## Settings reference

All settings live under `Dashboard`. In `trmnl.env`, write each level with a double underscore.

| Setting | Default | Description |
| --- | --- | --- |
| `Demo` | `false` | Use sample data instead of calling any service. |
| `TimeZone` | container zone | IANA zone for clocks and day labels. |
| `RefreshSeconds` | `300` | How long a dashboard device sleeps between polls. Minimum 60. |
| `CacheSeconds` | `60` | How long to reuse fetched data. |
| `DefaultLayout` | none | Layout for devices that aren't listed. Leave empty to keep the upload flow. |
| `Devices[n].Id` / `Name` / `Layout` | | Device MAC address, header name, and `home` or `schnorbit`. |
| `HomeAssistant.BaseUrl` / `Token` | | Where Home Assistant runs, and its access token. |
| `HomeAssistant.Hero.Entity` / `Label` | | The big number and its label. |
| `HomeAssistant.Hero.Unit` | `min` | `s`, `min`, or `h` shows a duration such as *32m 42s*. Any other unit shows a number. |
| `HomeAssistant.Hero.Days` / `Aggregate` | `7` / `max` | Bars in the chart, and how a day becomes one bar: `max`, `mean`, or `last`. |
| `HomeAssistant.WeatherEntity` | | Weather entity for current conditions and the 5-day forecast. |
| `HomeAssistant.Sensors[n].Entity` / `Label` / `Icon` | | Rows in the Home card. Icons: `thermometer`, `droplet`, `door`, `dot`. |
| `HomeAssistant.ActivityEntity` / `ActivityLabel` | | Entity whose last change shows as "58 min ago". |
| `DogTaggerUrl` | | immich-dog-tagger backend, such as `http://dog-tagger:8000`. |
| `FloppySchnauzerUrl` | | Floppy Schnauzer, such as `http://floppy-schnauzer:8080`. |
| `Services[n].Name` / `Url` | | Health checks. A 2xx answer within 3 seconds counts as up. |

> [!TIP]
> Home Assistant keeps 10 days of history by default, so keep `Hero.Days` at 10 or less.

## Troubleshoot

- **A card says "Set …"**: That card's setting is empty. Add it to `trmnl.env` and restart the
  container.
- **A card is empty after you set it**: Run `docker logs trmnl_byos`. Each failed source logs a
  line that starts with `Dashboard: could not load`.
- **A service shows DOWN, but it works**: The health check URL must be reachable from the
  container. Use the container name, and make sure both containers share a network.
