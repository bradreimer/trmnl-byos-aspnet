# ADR-008: Weather comes from Open-Meteo, and Home Assistant supplies only home state

## Status

Accepted

## Context

The weather card read a Home Assistant weather entity and called its `weather.get_forecasts`
service, whose response shape changed between Home Assistant versions. The maintainer is fine
with moving features off Home Assistant when that helps
([#10](https://github.com/bradreimer/trmnl-byos-aspnet/issues/10)).

## Decision

- The weather source calls the Open-Meteo forecast API with `Dashboard:Weather:Latitude` and
  `Longitude`: current temperature and WMO weather code, and six days of highs, lows, codes, and
  precipitation, in the location's time zone. No key is needed.
- `WeatherCodes.ToCondition` maps WMO codes to the condition names the icons use, such as `rainy`.
- Home Assistant supplies only what only it knows: home sensors, the last-activity line, and
  samples for metrics with an `Entity`.

## Alternatives considered

- **Keep the Home Assistant weather entity.** Works, but the dashboard then fails whenever Home
  Assistant is down or changes the service.
- **A keyed API, such as OpenWeather.** Another secret to manage, for the same data.

## Consequences

- The weather card works without Home Assistant.
- The server needs outbound HTTPS to `api.open-meteo.com`. `Dashboard:Weather:BaseUrl` can point
  at a self-hosted Open-Meteo instead.
- Open-Meteo's free tier is for non-commercial use, which fits a home dashboard.
