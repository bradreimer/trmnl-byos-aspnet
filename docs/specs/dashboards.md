# Dashboards

Tracking issue: [#8](https://github.com/bradreimer/trmnl-byos-aspnet/issues/8).

The weather source is tracked in [#10](https://github.com/bradreimer/trmnl-byos-aspnet/issues/10).
Previews of planned screens are tracked in [#16](https://github.com/bradreimer/trmnl-byos-aspnet/issues/16).
The countdown card and weather places are tracked in [#25](https://github.com/bradreimer/trmnl-byos-aspnet/issues/25).

## Purpose

This spec states what the server draws for a device mapped to a dashboard: the cards, the layouts,
the data sources, and how a card behaves when its source is missing. The design is in
[ADR-004](../adr/ADR-004-server-drawn-one-bit-png.md),
[ADR-005](../adr/ADR-005-cards-are-plug-in-modules.md), and
[ADR-006](../adr/ADR-006-rendering-is-pure.md). How it works today is in
[Dashboard rendering](../knowledge/dashboard-rendering.md).

## User story

As the owner of two TRMNLs, I want each one to show a dashboard that the server draws from my
home, my services, and my own numbers, so that I see what matters without opening a phone.

## Goals

- Each device shows a layout, chosen by its ID.
- A layout is data, so a new arrangement needs no code.
- A card is one class and one registry line.
- A missing or failing source empties only its own cards, and says what to set.

## Non-goals

- Interactive screens. The panel has no touch.
- Colors or grays. The panel is black and white; gray is dithered.
- Editing layouts in a browser. Layouts are settings.

## Requirements

### Devices and layouts

- `Dashboard:Devices` maps a device ID to a layout and a header name. A device that isn't mapped
  shows the `setup` layout: one `setup` card with its ID and the two settings that map it. The
  setup layout isn't offered as a built-in layout.
- The built-in layouts are `home` (metric, metric bars, weather, home) and `homelab`
  (services, pack, scores).
- `Dashboard:Layouts` adds layouts. A slot is `Card`, `X`, `Y`, `Width`, `Height`, and an
  optional `Option`. A configured layout with a built-in ID replaces the built-in one.
- A slot is at least 60 × 60 pixels and lies inside the image, below the 34-pixel header bar.
- The header bar shows the device name, the date, the time of the render, and the battery when
  the device sends its voltage.

### Cards

| ID | Draws | Reads | Option |
| --- | --- | --- | --- |
| `metric` | A number in large type and a 24-hour sparkline | `Metrics` | Metric ID; the first metric when empty |
| `metric-bars` | Daily or weekly bars from zero, with a scale | `Metrics` | Metric ID |
| `weather` | Conditions, temperature, high and low, and 5 forecast days | `Weather`, `Places` | A place ID from `Dashboard:Weather:Places`; the home weather when empty |
| `home` | Sensor rows, the last activity, and a fresh note | `Home`, `Note` | |
| `services` | Health checks, with services that are down first in black bands | `Services` | Title; "Services" when empty |
| `pack` | The top 5 named pets by photo count | `Pack` | |
| `scores` | This week's top 3 Floppy Schnauzer scores, and a fresh note | `WeeklyScores`, `Note` | |
| `countdown` | Days to go in large type, weeks and days, the share of the wait that has passed, and the next milestone | `Countdown` | |
| `setup` | The device's ID and the settings that map it | The header name, which is the ID | |

- A card whose member is null draws its title and a hint that names the setting, such as
  "Set Dashboard:Weather". It never draws made-up values.
- A bar with no readings is left empty; it isn't drawn as zero.

### Sources

| Source | Fills | Turned on by |
| --- | --- | --- |
| Metrics | `Metrics` | `Dashboard:Metrics` has an entry ([metric history spec](metric-history.md)) |
| Open-Meteo | `Weather`, `Places` | `Dashboard:Weather:Latitude` and `Longitude`, or an entry in `Dashboard:Weather:Places` |
| Home Assistant | `Home` | `Dashboard:HomeAssistant:BaseUrl`, and sensors or an activity entity |
| immich-dog-tagger | `Pack` | `Dashboard:DogTaggerUrl` |
| Floppy Schnauzer | `WeeklyScores` | `Dashboard:FloppySchnauzerUrl` |
| Service checks | `Services` | `Dashboard:Services` has an entry |
| Countdown | `Countdown` | `Dashboard:HomeAssistant:BaseUrl` and `Dashboard:Countdown:Entity` |

- Sources run in parallel, with a 10-second timeout per call. A service check is up when it
  answers 2xx within 3 seconds.
- Fetched data is reused for `Dashboard:CacheSeconds` (60), so devices that wake together cause
  one round of calls. A metric push clears the cache.
- Open-Meteo is called with the location, `temperature_unit`, `timezone=auto`, and
  `forecast_days=6`. WMO weather codes map to the icon names in `WeatherCodes`.
- Each entry in `Dashboard:Weather:Places` is fetched the same way, in the home unit, in parallel
  with the home location. One failed call fails the whole source, so every weather card shows its
  hint. Place IDs ignore case.

### Countdown

- The countdown source reads `Dashboard:Countdown:Entity`, and `StartEntity` when it's set, from
  Home Assistant. The first ten characters of the state, `yyyy-MM-dd`, are the date. A target
  that isn't a date fails the source; a start that isn't a date only hides the progress bar.
- The card works out where the countdown stands from the render's date in the dashboard's time
  zone, so it changes at midnight without a new fetch:
  - Days to go is the target date minus today.
  - The progress bar is the days since the start over the days from the start to the target,
    from 0% to 100%.
  - The milestones are 100, 50, 30, 14, 7, and 1 days to go. The next one is the largest at or
    below the days to go, so on the day itself it reads "Milestone today". With more than 100
    days to go, it counts down to 100.
  - On the date it shows "Today's the day!", and after it "Welcome home". There is no end date.

### Notes

- `POST /api/dashboard/note` with `{ "text", "title" }` stores one note in memory. Text is required
  and at most 280 characters, or the answer is 400. The `home` and `scores` cards show it for 12
  hours.

### Settings are checked at startup

- The server doesn't start, and names the setting, when: Home Assistant has a URL but no token;
  a device or the default names a layout that doesn't exist; a layout slot names an unknown card
  or doesn't fit; only one weather coordinate is set; a weather place is malformed, listed twice,
  or missing a coordinate; a `weather` slot names a place that isn't listed; the countdown names
  an entity but Home Assistant has no URL; a metric is malformed; or the time zone is
  unknown ([ADR-003](../adr/ADR-003-secrets-from-env.md)).

### Previews

- `GET /dashboards/{layout}.png` draws a layout with the current data. `?device=` sets the header
  name. An unknown layout answers 404.
- With `Dashboard:Demo` set to `true`, every source is replaced by `DemoData`.
- The landing page at `/` shows a **Planned screens** section: for each device in
  `Dashboard:Devices`, its ID, layout, and last-seen time ("not seen yet" before its first poll),
  and its screen from `/dashboards/{layout}.png?device={name}`. A device can be checked before it
  is set up. With no devices mapped, the section names the two settings that map one.
- The landing page also shows a **Layouts** section with a preview of every layout, built-in and
  configured.

## Acceptance criteria

- Every card renders, with empty data and with demo data, to an 800 × 480 1-bit PNG, and the same
  input gives the same bytes.
- A configured layout renders at `/dashboards/{id}.png`.
- A mapped device that has never polled appears on `/` with its planned screen, and every
  image URL on `/` answers with an 800 × 480 1-bit PNG.
- A source that fails leaves its member null while the others fill.
- Settings with a Home Assistant URL and no token stop the server with a message that names
  `Dashboard__HomeAssistant__Token`.
- An Open-Meteo response is parsed into conditions, highs, lows, and precipitation by day.
- A `weather` slot whose option is a place shows that place, and the home weather is unchanged.
- The countdown shows days to go before its date, "Today's the day!" on it, and "Welcome home"
  after it; with no data it draws a hint that names `Dashboard:Countdown:Entity`.

## Open questions

- Should a layout be able to change by time of day, such as a morning and an evening layout?
  Not planned until a layout needs it.
