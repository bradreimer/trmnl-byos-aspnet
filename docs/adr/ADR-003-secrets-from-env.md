# ADR-003: Settings and secrets come from `.env`, and the server stops when they're wrong

## Status

Accepted

## Context

The Home Assistant token is the server's only secret. Until December 2026 it was set in
`trmnl.env`, and nothing stopped the server from starting without it: the dashboard then showed
empty cards, and the cause was only in the logs. fibotrail's ADR-005 settled the same question by
reading secrets from the environment and failing at startup.

## Decision

- Settings and secrets reach the server as environment variables. Docker Compose loads them from
  `.env` at the repository root. ASP.NET Core reads nested settings written with double
  underscores, such as `Dashboard__HomeAssistant__Token`.
- `.env` is ignored by Git. `.env.example` lists every variable, with secret values empty.
- `DashboardOptionsValidator` checks the dashboard settings at startup (`ValidateOnStart`). A
  missing token for a configured Home Assistant, an unknown layout or card, or a malformed metric
  stops the server with a message that names the setting.

## Alternatives considered

- **Docker secrets.** Safer at rest, but needs Swarm or file mounts for one token.
- **Warn and continue.** That was the old behavior, and it hid mistakes behind blank cards.

## Consequences

- A typo in `.env` stops the container. `docker logs trmnl_byos` names the problem.
- Organization tests fail if `.env` is tracked, or if `.env.example` holds a secret value.
