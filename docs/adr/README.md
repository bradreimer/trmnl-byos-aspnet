# Architecture decision records

An architecture decision record (ADR) captures one significant architectural choice: what was
decided, why, and what follows from it. Write an ADR when a choice affects the direction of the
project or would be expensive to reverse.

## Rules

- One decision per file, named `ADR-NNN-short-title.md`, with a three-digit number and a
  lowercase, hyphenated title.
- Numbers run in order with no gaps. The next ADR takes the next number.
- The first line is `# ADR-NNN: Title`, and the number matches the file name.
- Every ADR has these sections, in this order: Status, Context, Decision, Alternatives
  considered, Consequences.
- Status is one of `Proposed`, `Accepted`, `Deprecated`, or `Superseded by ADR-NNN`.
- Don't rewrite an accepted ADR to change the decision. Write a new ADR and mark the old one
  superseded.
- List every ADR in the index below.

## Template

```markdown
# ADR-NNN: Title

## Status

Proposed

## Context

What situation forces a decision?

## Decision

What did we decide?

## Alternatives considered

What else did we weigh, and why did we set it aside?

## Consequences

What becomes easier or harder because of this decision?
```

## Index

| ADR | Decision | Status |
| --- | --- | --- |
| [ADR-001-technology-stack.md](ADR-001-technology-stack.md) | C# and ASP.NET Core for the server, SkiaSharp for drawing | Accepted |
| [ADR-002-one-container-devices-on-plain-http.md](ADR-002-one-container-devices-on-plain-http.md) | One container on a home server, and devices poll over plain HTTP | Accepted |
| [ADR-003-secrets-from-env.md](ADR-003-secrets-from-env.md) | Settings and secrets come from `.env`, and the server stops when they're wrong | Accepted |
| [ADR-004-server-drawn-one-bit-png.md](ADR-004-server-drawn-one-bit-png.md) | The server draws each screen as a 1-bit PNG | Accepted |
| [ADR-005-cards-are-plug-in-modules.md](ADR-005-cards-are-plug-in-modules.md) | Cards and data sources are plug-in modules behind a registry | Accepted |
| [ADR-006-rendering-is-pure.md](ADR-006-rendering-is-pure.md) | Rendering is pure, in its own project | Accepted |
| [ADR-007-metric-history-in-a-file.md](ADR-007-metric-history-in-a-file.md) | Metric history is kept in a file on the data volume | Accepted |
| [ADR-008-weather-from-open-meteo.md](ADR-008-weather-from-open-meteo.md) | Weather comes from Open-Meteo, and Home Assistant supplies only home state | Accepted |
