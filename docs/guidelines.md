# Project guidelines

These seven guidelines apply to every change. Each one states the rule, the method used to follow
it, and where it's enforced. If a guideline and another document disagree, fix the other document.

## 1. State intention and methodology plainly

**Rule.** Every document and design says what it's for and how it works. No vague concepts.

**Method.**

- Open with the purpose: what the document decides, specifies, or describes, and for whom.
- Name the mechanism. Write "`MetricStore.Append` adds one JSON line to `metrics.jsonl`", not "the
  server saves the data".
- Use numbers, names, and examples where an adjective would otherwise go.
- Say what isn't known yet, and what will settle it.

**Enforced by.** The fixed sections of ADRs and specs, which a test checks, and review. A reviewer
rejects a document that a newcomer couldn't act on.

## 2. Keep the project clean, simple, and organized at all times

**Rule.** Every file has one correct place, and every feature has a reason to exist. When the
organization stops fitting, or a feature has no user, stop and clean up before adding more.

**Method.**

- Follow [specs/project-organization.md](specs/project-organization.md).
- Prefer the simplest design that works: one class per job (SOLID), no speculative options, and
  no second way to do the same thing.
- Reevaluate features as you work. Remove a setting, endpoint, or script that nothing uses. This
  is a personal project, so a removal needs no deprecation period, alias, or compatibility shim.
  The one exception is the firmware contract in [specs/firmware-api.md](specs/firmware-api.md):
  the devices can't be changed, so it stays stable.
- When a new kind of file has no home, update that spec and its tests first, then add the file.
- A reorganization is its own work item and its own commit, separate from feature work.

**Enforced by.** The tests in `tests/organization/`, run by `./scripts/check.sh` and CI, and
review, which asks what each new feature is for.

## 3. Handle secrets through the environment, starting with `.env`, and fail fast

**Rule.** No secret is ever committed or logged, and a missing or wrong setting stops the server
at startup instead of drawing a broken screen.

**Method.**

- Settings and secrets reach the server as environment variables. Docker Compose loads them from
  a `.env` file.
- `.env` is ignored by Git. `.env.example` is committed and lists every variable with secret
  values left empty.
- `DashboardOptionsValidator` checks the dashboard settings when the server starts.

**Enforced by.** [ADR-003](adr/ADR-003-secrets-from-env.md), tests that fail if `.env` is tracked
or `.env.example` holds a secret value, and the validator's tests.

## 4. Use C# and .NET for the server, and SkiaSharp for drawing

**Rule.** The server is an ASP.NET Core minimal API in C#. Screens are drawn with SkiaSharp and
encoded by `MonochromePng`.

**Method.** The solution is in `apps/server`, on the .NET SDK in `global.json`. Private instance
fields start with `m_`, and private static fields with `s_`. Tests use MSTest.

**Enforced by.** [ADR-001](adr/ADR-001-technology-stack.md) and the naming rules in
`.editorconfig`.

## 5. Ship one container, and keep devices on plain HTTP

**Rule.** One image holds the whole server. Devices poll it over plain HTTP on port 2300.

**Method.** `docker/Dockerfile` builds a self-contained server into a `runtime-deps` image.
`docker/compose.yml` publishes port 2300 and mounts `/data`. `docker/compose.schnorbit.yml` adds
the Schnorbit networks.

**Enforced by.** [ADR-002](adr/ADR-002-one-container-devices-on-plain-http.md) and the
[release spec](specs/release.md).

## 6. Keep drawing pure, and make each card and source a plug-in

**Rule.** Drawing is a pure function of the data, the layout, and the time. A card or a data
source is one class and one registry line.

**Method.**

- `TrmnlByos.Dashboard` has no HTTP, no files, and no clock. Side effects live in the server
  project.
- Cards are listed in `CardRegistry.All`, and sources in `AddDashboards`.
- A card with no data draws a hint that names the setting, never made-up numbers.

**Enforced by.** [ADR-005](adr/ADR-005-cards-are-plug-in-modules.md),
[ADR-006](adr/ADR-006-rendering-is-pure.md), the project references, and renderer tests that
draw every registered card with empty and full data.

## 7. Validate new functionality with unit tests, and pass formatting and analyzers

**Rule.** New functionality comes with a unit test. Every check-in passes the formatting and
analyzer checks, with warnings treated as errors.

**Method.**

- `./scripts/check.sh` runs every formatter check, analyzer, and test. Run it before each commit.
- CI runs the same script on every push and pull request, and a failing check blocks the merge.
- A new endpoint gets an integration test through `WebApplicationFactory<Program>`. A bug fix
  comes with a regression test.

**Enforced by.** [specs/quality-gates.md](specs/quality-gates.md), CI, and tests that fail if the
check script drops a required step.
