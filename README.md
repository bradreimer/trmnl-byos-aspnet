# TRMNL BYOS server

A self-hosted server for [TRMNL](https://usetrmnl.com/) e-ink displays, in ASP.NET Core. It speaks
the TRMNL [BYOS firmware API](https://github.com/usetrmnl/byos_hanami/blob/main/doc/api.adoc), so
your devices need no cloud, and it draws its own dashboards: each time a device wakes up, the
server draws a fresh 800 × 480 black-and-white image from your numbers, the weather, your home,
and your other services.

| `home` | `schnorbit` |
| --- | --- |
| ![The home layout: a tracked number with its trend, weekly bars, the weather, and home sensors](docs/knowledge/images/dashboard-home.png) | ![The schnorbit layout: service health, named pets, and game scores](docs/knowledge/images/dashboard-schnorbit.png) |

## Features

- **Dashboards drawn on the server.** Seven cards (a big number, its bars, weather, home sensors,
  service health, your pets, and game scores) arranged by layouts that you can change in settings.
- **Your own history.** Push any number to `POST /api/metrics/{id}`, or sample a Home Assistant
  entity, and chart it by day or week for up to 400 days.
- **Weather without a key**, from Open-Meteo.
- **Uploads still work.** A device that isn't mapped to a dashboard shows the images you push to
  it, as before.
- **One small container** for amd64 and arm64, with a health check.

## Install

You need Docker. Copy the settings, fill them in, and start the server:

```bash
curl -fsSLO https://raw.githubusercontent.com/bradreimer/trmnl-byos-aspnet/main/.env.example
mv .env.example .env        # then edit .env
docker run -d --name trmnl_byos -p 2300:3000 -v trmnl-data:/data \
  --env-file .env --restart unless-stopped ghcr.io/bradreimer/trmnl-byos-aspnet:latest
```

Then point each TRMNL at `http://<this machine>:2300` in its Wi-Fi setup portal.

To try the dashboards first, add `-e Dashboard__Demo=true` and open
`http://localhost:2300/dashboards/home.png`.

## Use

- Open `http://<server>:2300` to see every device that has checked in, with its ID, battery, and
  latest screen.
- Map a device to a layout in `.env`, with `Dashboard__Devices__0__Id` and
  `Dashboard__Devices__0__Layout`. The device shows the dashboard from its next wake-up.
- Push a reading to a metric:

  ```bash
  curl -X POST http://<server>:2300/api/metrics/ea -H "Content-Type: application/json" -d '{"value": 32.7}'
  ```

- Show a short note, such as a doorbell compliment, for 12 hours:

  ```bash
  curl -X POST http://<server>:2300/api/dashboard/note -H "Content-Type: application/json" \
    -d '{"title": "Doorbell", "text": "Nice hat!"}'
  ```

- Push an image to a device that isn't mapped: `POST /api/screens/{id}/image` with the PNG or JPEG
  as the body.

Every setting is listed in [Running in Docker](docs/knowledge/running-in-docker.md). To run it
beside Home Assistant and Immich, see [Running on Schnorbit](docs/knowledge/running-on-schnorbit.md).

## Documentation

- [Running in Docker](docs/knowledge/running-in-docker.md): image tags, `/data`, and every setting.
- [Dashboards spec](docs/specs/dashboards.md): devices, layouts, cards, and sources.
- [Firmware API spec](docs/specs/firmware-api.md): the endpoints the devices call.
- [Documentation map](docs/README.md): guidelines, decisions, specs, and status.
- [Contributing](CONTRIBUTING.md): how to build, test, and change the server.

## License

MIT. See [LICENSE](LICENSE). The Inter font is under the SIL Open Font License 1.1; see
`apps/server/src/TrmnlByos.Dashboard/Fonts/OFL.txt`.
