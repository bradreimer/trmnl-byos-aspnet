# Running on a home lab

This document shows how to run the server on a home server, so that the
TRMNL devices show dashboards drawn from Home Assistant, Open-Meteo, the server's own metrics, and
the other home lab projects. For the image and every setting, see
[Running in Docker](running-in-docker.md).

| Layout | What it shows | Preview |
| --- | --- | --- |
| `home` | A tracked number with a 24-hour trend, its weekly bars, the weather and forecast, and home sensors | ![Home layout](images/dashboard-home.png) |
| `homelab` | Health of the home lab services, the named pets from immich-dog-tagger, and this week's Floppy Schnauzer leaders | ![Home lab layout](images/dashboard-homelab.png) |

## How it works

Think of the server as a print shop. Each time a TRMNL wakes up, it asks for its page. The server
collects the latest numbers, prints a fresh page, and hands back its address.

```text
TRMNL ──GET /api/display──▶ trmnl-byos ──▶ metrics.jsonl     (own history, pushed or sampled)
                               │        ├─▶ Open-Meteo        (weather and forecast)
                               │        ├─▶ Home Assistant    (sensors, door, metric samples)
                               │        ├─▶ dog-tagger        (/metrics)
                               │        ├─▶ floppy-schnauzer  (/api/scores/top)
                               │        └─▶ health checks     (Immich, Fibotrail, ...)
                               ▼
                    800×480 drawing ─▶ dithered 1-bit PNG ─▶ /screens/<hash>.png
```

The server reuses fetched data for 60 seconds, so two devices that wake up together cause one
round of calls. A device that isn't listed in the settings shows its ID and the settings that map it.

## Prerequisites

- Docker and Docker Compose 2 on the server.
- The Traefik `proxy` network and the Immich `immich_default` network. Run `docker network ls` to
  check their names.
- A Home Assistant long-lived access token, if you use the home card or sample metrics. In Home
  Assistant, open your profile, select **Security**, and then create a token under
  **Long-lived access tokens**.

## Deploy

1. Clone this repository on the server and go to its folder.

1. Copy the example settings, and then open the copy.

   ```bash
   cp .env.example .env
   ```

1. In `.env`, set these values:

   - `Dashboard__HomeAssistant__Token`: your Home Assistant token. The server won't start without
     it while `Dashboard__HomeAssistant__BaseUrl` is set.
   - `Dashboard__Devices__0__Id` and `Dashboard__Devices__1__Id`: the MAC address of each TRMNL. The
     landing page at `http://<server>:2300` lists every device that has checked in.
   - `Dashboard__Weather__Latitude` and `Dashboard__Weather__Longitude`: your home.
   - The entity IDs, such as `sensor.indoor_temperature`, so they match your Home Assistant.

1. Start the server.

   ```bash
   docker compose -f docker/compose.yml -f docker/compose.homelab.yml --env-file .env up -d
   ```

   The home lab file runs the published image. To build from the checkout instead, add `--build`
   and set `TRMNL_IMAGE=trmnl-byos`.

1. Check that the container is healthy and that `.env` was accepted:

   ```bash
   docker ps --filter name=trmnl_byos
   docker logs trmnl_byos | head
   ```

1. Open `http://<server>:2300/` in a browser. **Planned screens** shows each mapped device's
   screen, before the device is set up, and **Layouts** shows every layout.

1. Point each TRMNL at `http://<server-ip>:2300` in its Wi-Fi setup portal.

> [!NOTE]
> Devices poll over plain HTTP on port 2300. The ESP32 firmware may not trust the certificate that
> Traefik serves for `*.<your-domain>`, so keep the port published even if you add the
> Traefik route below. See [ADR-002](../adr/ADR-002-one-container-devices-on-plain-http.md).

## Use your own layout name and title

The layout names and the services card title are generic, so the repository doesn't name your
server. To use your own, define a layout in `.env`, which is never committed. This copy of
`homelab` is named `my-server`, and its services card is titled "My server":

```bash
Dashboard__Layouts__0__Id=my-server
Dashboard__Layouts__0__Slots__0__Card=services
Dashboard__Layouts__0__Slots__0__Option=My server
Dashboard__Layouts__0__Slots__0__X=10
Dashboard__Layouts__0__Slots__0__Y=44
Dashboard__Layouts__0__Slots__0__Width=370
Dashboard__Layouts__0__Slots__0__Height=426
Dashboard__Layouts__0__Slots__1__Card=pack
Dashboard__Layouts__0__Slots__1__X=390
Dashboard__Layouts__0__Slots__1__Y=44
Dashboard__Layouts__0__Slots__1__Width=400
Dashboard__Layouts__0__Slots__1__Height=250
Dashboard__Layouts__0__Slots__2__Card=scores
Dashboard__Layouts__0__Slots__2__X=390
Dashboard__Layouts__0__Slots__2__Y=304
Dashboard__Layouts__0__Slots__2__Width=400
Dashboard__Layouts__0__Slots__2__Height=166
Dashboard__Devices__1__Layout=my-server
```

The preview is at `http://<server>:2300/dashboards/my-server.png`.

## Update

```bash
docker compose -f docker/compose.yml -f docker/compose.homelab.yml --env-file .env pull
docker compose -f docker/compose.yml -f docker/compose.homelab.yml --env-file .env up -d
curl -s http://<server>:2300/health
```

`/health` reports the version that's running.

### Move from the 2025 setup

The 2025 setup ran `docker-compose.yml` from the repository root, with `./data` mounted on `/data`
and the settings in `trmnl.env`. To move:

1. Rename `trmnl.env` to `.env`. Replace `Dashboard__HomeAssistant__Hero__*` with a
   `Dashboard__Metrics__0__*` entry whose `Entity` is the old hero entity, and replace
   `Dashboard__HomeAssistant__WeatherEntity` with the `Dashboard__Weather__*` coordinates.
1. Stop the old container: `docker compose -f docker-compose.yml down`, from the old checkout.
1. Start the new one as shown in [Deploy](#deploy). Images from `./data` aren't needed: the server
   draws a fresh screen on every poll. Turn off the Home Assistant automation that pushed images;
   the server no longer accepts them.

## Push a metric

Any number can be charted. Declare it in `.env`, then push readings:

```bash
curl -X POST http://<server>:2300/api/metrics/commute \
  -H "Content-Type: application/json" \
  -d '{"value": 32.7}'
```

From Home Assistant, a REST command does the same:

```yaml
rest_command:
  trmnl_metric:
    url: "http://<server-ip>:2300/api/metrics/{{ id }}"
    method: post
    content_type: "application/json"
    payload: '{"value": {{ value }}}'
```

## Add a Traefik route (optional)

To open the landing page at `https://trmnl.<your-domain>`, add a dynamic file such as
`traefik-trmnl.yml` in Traefik's dynamic configuration folder:

```yaml
http:
  routers:
    trmnl:
      rule: "Host(`trmnl.<your-domain>`)"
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
       url: "http://<server-ip>:2300/api/dashboard/note"
       method: post
       content_type: "application/json"
       payload: '{"title": "Doorbell", "text": {{ text | tojson }}}'
   ```

1. In the automation that calls the compliment service, add an action that passes its
   `compliment` value to `rest_command.trmnl_note` as `text`.

To test it without the doorbell, run:

```bash
curl -X POST http://<server>:2300/api/dashboard/note \
  -H "Content-Type: application/json" \
  -d '{"title":"Doorbell","text":"That scarf is a whole mood."}'
```

## Troubleshoot

- **The container stops right after it starts**: Run `docker logs trmnl_byos`. A wrong setting is
  named in the `OptionsValidationException` line, under "Hosting failed to start".
- **A card says "Set …"**: That card's setting is empty. Add it to `.env` and restart the
  container.
- **A card is empty after you set it**: Run `docker logs trmnl_byos`. Each failed source logs a
  line that starts with `Dashboard: source`.
- **A service shows DOWN, but it works**: The health check URL must be reachable from the
  container. Use the container name, and make sure both containers share a network.

## Source

Written for the first dashboards on 2026-12-06 and updated for
[#5](https://github.com/bradreimer/trmnl-byos-aspnet/issues/5) the same day. The network names
and paths come from the maintainer's setup; they aren't checked by a test.
