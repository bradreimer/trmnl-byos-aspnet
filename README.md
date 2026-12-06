# TRMNL BYOS Server (ASP.NET Core)

A lightweight, self‑contained .NET server that implements the TRMNL BYOS firmware API and the image ingestion API used by TRMNL HA (Home Assistant). This project is designed to run cleanly on Synology, Docker, Linux, or any container host.

## API Reference

This implementation is based on the TRMNL BYOS API documentation at:

[https://github.com/usetrmnl/byos_hanami/blob/main/doc/api.adoc](https://github.com/usetrmnl/byos_hanami/blob/main/doc/api.adoc)

The firmware interacts with three core endpoints:

1. GET `/api/setup`
2. GET `/api/display`
3. POST `/api/log`

For compatibility with older clients, POST `/api/logs` is also accepted as an alias.

The BYOD server also supports:

1. POST `/api/screens/{id}/image`
2. GET `/screens/{id}.jpg`
3. GET `/` (default landing page with service/device status)
4. GET `/health` (JSON health check)
5. GET `/dashboards/{layout}.png` (live dashboard preview: `home` or `schnorbit`)
6. POST `/api/dashboard/note` (show a short message, such as a doorbell compliment)

All request/response bodies are strongly typed using C# type-safe objects (DTOs).

## Features

- Fully type‑safe minimal API (ASP.NET Core)
- Implements all firmware endpoints from the TRMNL BYOS spec
- Supports BYOD image upload and retrieval
- Automatically retains only the latest 10 uploaded images per device (configurable via `Uploads:MaxImagesPerDevice`)
- Self‑contained Linux‑x64 Docker image
- Synology‑friendly `docker-compose.yml`
- In‑memory screen registry with disk‑backed image storage
- Clean, extendable architecture

## Dashboards

The server can draw its own screens. Map a device to a layout, and each display poll returns a
fresh 1-bit PNG built from Home Assistant, immich-dog-tagger, Floppy Schnauzer, and health checks
of your other services.

| `home` | `schnorbit` |
| --- | --- |
| ![Home layout](docs/images/dashboard-home.png) | ![Schnorbit layout](docs/images/dashboard-schnorbit.png) |

To try it with sample data, run the server with `Dashboard__Demo=true` and open
`/dashboards/home.png`. To deploy it on Schnorbit, see [Run the dashboards on Schnorbit](docs/SCHNORBIT.md).

Devices that you don't map keep the upload flow.

## Running with Docker

```bash
docker compose up -d --build
```

Server will be available at:

[http://localhost:2300](http://localhost:2300)

Images are stored in:

```plain
./data/
```

## Project Structure

```plain
TrmnlByos/
  Program.cs
  Models/
    SetupModel.cs
    LogModels.cs
    DisplayModels.cs
    DashboardModels.cs
    ScreenInfo.cs
  Dashboard/
    DashboardOptions.cs       settings bound from "Dashboard"
    DashboardDataService.cs   Home Assistant + Schnorbit service calls, cached
    DashboardRenderer.cs      home and schnorbit layouts
    Icons.cs                  weather and sensor icons
    MonochromePng.cs          dithering + 1-bit PNG encoder
  Fonts/                      Inter (SIL OFL 1.1)
docs/SCHNORBIT.md
Dockerfile
docker-compose.yml
docker-compose.schnorbit.yml
trmnl.env.example
README.md
AGENTS.md
.gitignore
```
