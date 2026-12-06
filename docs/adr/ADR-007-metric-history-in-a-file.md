# ADR-007: Metric history is kept in a file on the data volume

## Status

Accepted

## Context

The home layout's big number and bar chart came from Home Assistant's history API
([#9](https://github.com/bradreimer/trmnl-byos-aspnet/issues/9)). Home Assistant keeps 10 days of
history by default, so the chart couldn't show weeks, and any number that wasn't an entity
couldn't be charted. Floppy Schnauzer's ADR-005 and immich-dog-tagger's ADR-001 keep their own
state in a file on a volume.

## Decision

- `MetricStore` appends each reading to `/data/metrics.jsonl` as one line of JSON:
  `{"m":"commute","t":"2026-12-06T18:00:00+00:00","v":32.7}`. It reads the file at startup and keeps the
  readings in memory, behind a lock.
- At startup, readings older than 400 days and corrupt lines are dropped, and the file is
  rewritten through a temporary file.
- Readings arrive by `POST /api/metrics/{id}`, or by sampling a Home Assistant entity on each
  refresh. A sample equal to the last one is skipped unless the last one is 30 minutes old.
- Only metrics listed in `Dashboard:Metrics` are accepted.

## Alternatives considered

- **SQLite.** Real queries, but a native library and a schema for one table that a list serves.
- **Raise Home Assistant's `purge_keep_days`.** Grows Home Assistant's database for every entity,
  and still needs Home Assistant for numbers that aren't entities.
- **InfluxDB or Prometheus.** A second container to run for a few readings an hour.

## Consequences

- History survives a new image as long as the volume is kept.
- A year of a reading every 5 minutes is about 105,000 lines, roughly 6 MB, read in well under a
  second.
- One server process owns the file. Two replicas on one volume would lose writes.
