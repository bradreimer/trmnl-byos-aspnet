# Metric history

Tracking issue: [#9](https://github.com/bradreimer/trmnl-byos-aspnet/issues/9).

## Purpose

The home layout's big number and its bars need history longer than Home Assistant keeps, and some
numbers aren't Home Assistant entities at all. This spec states how the server keeps its own
history of a few named numbers, and how readings arrive. The storage decision is in
[ADR-007](../adr/ADR-007-metric-history-in-a-file.md).

## User story

As the owner of the dashboard, I want to chart any number I care about by week, from a script, a
phone shortcut, or a Home Assistant entity, so that the chart shows months, not 10 days.

## Goals

- A metric is declared once, in settings, and charted by any `metric` or `metric-bars` card.
- A reading arrives by push or by sampling, and survives a new image.
- Bars group readings by local day or ISO week.

## Non-goals

- A general time-series database. A few metrics, a few readings an hour.
- Deleting or editing a reading through the API. Edit `metrics.jsonl` while the server is stopped.
- Authentication on the push endpoint ([ADR-002](../adr/ADR-002-one-container-devices-on-plain-http.md)).

## Requirements

### Declaring a metric

- `Dashboard:Metrics` lists metrics. Each has:

  | Setting | Default | Rule |
  | --- | --- | --- |
  | `Id` | | Lowercase letters, digits, and hyphens, up to 40 characters, unique |
  | `Label` | the ID | Shown on the cards |
  | `Unit` | none | `s`, `min`, or `h` makes a duration, drawn in minutes as *32m 42s* |
  | `Entity` | none | A Home Assistant entity to sample; needs `Dashboard:HomeAssistant` |
  | `Bucket` | `week` | `week` (Monday to Sunday) or `day` |
  | `Buckets` | 8 | Bars to draw, 1 to 60 |
  | `Aggregate` | `max` | `max`, `mean`, `last`, or `sum` of a bucket's readings |

### Readings

- `POST /api/metrics/{id}` with `{ "value": 32.7, "at": "2026-12-06T18:00:00Z" }` stores one
  reading in the metric's unit. `at` is optional and defaults to now. The answer is 200 with
  `{ "id", "value", "at" }`.
- An ID that isn't declared answers 404. A time more than 5 minutes ahead, or older than 400
  days, answers 400.
- A metric with an `Entity` is sampled each time the dashboard data refreshes. A numeric state is
  stored; `unavailable` is skipped. A sample equal to the newest reading is skipped unless that
  reading is 30 minutes old.

### Storage

- Readings are appended to `metrics.jsonl` in the data directory (`/data` in the image), one JSON
  object per line: `m` (metric ID), `t` (ISO 8601 time), and `v` (value). `Metrics:Path`
  overrides the file.
- At startup, lines that don't parse and readings older than 400 days are dropped, and the file is
  rewritten.

### Drawing

- `Current` is the newest reading. The sparkline is the last 24 hours, at most 96 points.
- Buckets are counted back from the bucket that holds today, in `Dashboard:TimeZone`. A bucket
  with no readings is empty, not zero.

## Acceptance criteria

- A pushed reading is in the file and on the next render.
- Readings survive a restart, in time order, even when one arrived late.
- A corrupt line and a 401-day-old reading are dropped at startup, and the rest load.
- Weekly buckets start on Monday, and a reading late on Sunday counts in that week.
- An unchanged sample within 30 minutes isn't stored twice.

## Open questions

- Should the push endpoint accept several readings at once, to import old data? Add it when an
  import is needed.
