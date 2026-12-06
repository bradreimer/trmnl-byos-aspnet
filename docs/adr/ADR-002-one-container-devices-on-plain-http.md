# ADR-002: One container on Schnorbit, and devices poll over plain HTTP

## Status

Accepted

## Context

The server runs on Schnorbit, the maintainer's home server, beside Immich, Home Assistant, and the
other projects. Traefik serves them at `*.schnorbit.home.arpa` with a private certificate. The
TRMNL firmware runs on an ESP32 and may not trust that certificate. The devices and Schnorbit are
on the same home network.

## Decision

- One image holds the whole server. `docker/Dockerfile` builds it, and `docker/compose.yml` runs
  it with a named volume on `/data`.
- `docker/compose.schnorbit.yml` adds the Traefik `proxy` network and the `immich_default` network,
  so the server reaches the other projects by container name.
- Port 2300 on the host stays published, and devices poll `http://<schnorbit>:2300`. Browsers may
  use the Traefik route over HTTPS.

## Alternatives considered

- **Devices over HTTPS through Traefik.** Needs the private CA on each device, which the firmware
  doesn't support in its setup portal.
- **A separate container per data source.** More to run and update, for sources that each take
  one HTTP call.

## Consequences

- Anything on the home network can call the API, including `POST /api/metrics/{id}` and
  `POST /api/dashboard/note`. The server holds no secret that those endpoints expose.
- Upgrading is one image pull.
