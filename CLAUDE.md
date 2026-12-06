# CLAUDE.md

Guidance for Claude Code when working in this repository.

## What this project is

A self-hosted server for TRMNL e-ink displays. It implements the TRMNL BYOS firmware API, and it
draws its own dashboards: for each device mapped to a layout, every display poll returns a fresh
800 × 480 1-bit PNG built from the server's own metrics, Open-Meteo, Home Assistant, and the other
home lab projects. It runs as one Docker container on a home server.

```text
TRMNL ─GET /api/display─▶ FirmwareEndpoints ─▶ DashboardService ─▶ sources (parallel, cached 60 s)
                                                     │                  └─▶ DashboardData
                                                     ▼
                         ScreenStore ◀─ 1-bit PNG ◀─ DashboardRenderer (pure) ◀─ layout + cards
```

The full picture is in
[docs/knowledge/dashboard-rendering.md](docs/knowledge/dashboard-rendering.md). The firmware
contract is in [docs/specs/firmware-api.md](docs/specs/firmware-api.md), which follows the
[BYOS API reference](https://github.com/usetrmnl/byos_hanami/blob/main/doc/api.adoc).

## Project guidelines

Seven guidelines apply to every change. The full text, with the method for each, is in
[docs/guidelines.md](docs/guidelines.md).

1. **Be plain.** Every document and design states its intention and its methodology. Name the
   mechanism, use numbers, and say what isn't known yet.
2. **Stay clean and simple.** Every file has one place, and every feature has a reason. Remove
   what nothing uses, and reorganize when the layout stops fitting, as its own work item.
3. **Protect secrets, fail fast.** Settings and secrets come from environment variables, starting
   with `.env`. Never commit or log a secret. A wrong setting stops the server at startup.
4. **C# server, SkiaSharp drawing.** The server is ASP.NET Core in `apps/server`.
5. **One container, plain HTTP for devices.** Devices poll port 2300.
6. **Pure drawing, plug-in cards and sources.** `TrmnlByos.Dashboard` has no side effects. A card
   or a source is one class and one registry line.
7. **Tested, formatted, analyzed.** New functionality comes with a unit test. Every check-in
   passes `./scripts/check.sh`.

## Spec-driven, work-item-driven development

This workflow is required. Follow it before you write code for any meaningful change:

1. Check [docs/specs/](docs/specs/) for a spec that covers the behavior. If none exists for a
   device-facing or cross-cutting change, write one first. The template is in
   [docs/specs/README.md](docs/specs/README.md).
2. Check [GitHub Issues](https://github.com/bradreimer/trmnl-byos-aspnet/issues) for an implementation-sized work item. If none exists, create one
   with the template that matches:
   - **User Story** for a scoped capability.
   - **Bug Report** for a defect.
   - **Feature Request** for an idea that isn't scoped yet.

   The issue number is the work item ID. Reference it in the commit body, for example
   `Closes #123`.
3. Implement in small, focused commits with tests.
4. Update [docs/status.md](docs/status.md) and the relevant spec as progress changes.
5. Record each significant architectural decision as an ADR in [docs/adr/](docs/adr/).
6. Record what you learned that others need later as a knowledge document in
   [docs/knowledge/](docs/knowledge/).

## Where things go

Project organization is strict, and tests enforce it. The rules are in
[docs/specs/project-organization.md](docs/specs/project-organization.md).

| Content | Location | Rule |
| --- | --- | --- |
| Work items | GitHub Issues | Never a Markdown file in `docs/` |
| Architectural decisions | `docs/adr/ADR-NNN-short-title.md` | Numbered in order, fixed sections, listed in the index |
| Behavioral specs | `docs/specs/short-title.md` | Fixed sections, linked to a tracking issue, listed in the index |
| Reference knowledge | `docs/knowledge/short-title.md` | Listed in the index; images in `docs/knowledge/images/` |
| Planning and progress | `docs/roadmap.md` and `docs/status.md` | No other loose files in `docs/` |
| Server | `apps/server/` | A .NET solution; each project in `src/` has a test project in `tests/` |
| Secrets | `.env` (never committed) | `.env.example` lists the variables, with secret values empty |
| Docker files | `docker/` | Dockerfile and compose files |
| Scripts | `scripts/` | Shell scripts for checks and deployment |
| Organization tests | `tests/organization/` | Pure rules in `rules.mjs`, with their own tests |

Inside `apps/server/src`, each folder has one job:

| Folder | Holds | Must not |
| --- | --- | --- |
| `TrmnlByos.Dashboard/` | Data types, math, `Cards/`, `Drawing/`, `Fonts/`, layouts, the renderer | Call HTTP, read files, or read the clock |
| `TrmnlByos/Firmware/` | The endpoints the firmware calls, and the images it fetches | Draw |
| `TrmnlByos/Screens/` | `ScreenStore` (devices and images) and the landing page | Know about dashboards' data |
| `TrmnlByos/Dashboard/` | Settings, their validator, `DashboardService`, endpoints, and `Sources/` | Draw directly; it calls the renderer |
| `TrmnlByos/Metrics/` | `MetricStore` and `POST /api/metrics/{id}` | |
| `TrmnlByos/Models/` | Request and response types, with JSON field names in snake case | Change a field name without a new endpoint version |

Don't add a new top-level file or folder, or a new folder under `docs/`, without updating the
project organization spec and its tests in the same change.

When documents disagree, the order of authority is: ADRs, then specs, then knowledge documents.

## Working conventions

- Keep the firmware contract in [docs/specs/firmware-api.md](docs/specs/firmware-api.md) stable:
  the devices can't be changed. Everything else is free to change. Don't add aliases or
  compatibility shims; remove what nothing uses.
- Add an endpoint in the `Map...` extension of its folder, not in `Program.cs`, and give it an
  integration test through `WebApplicationFactory<Program>` (see `TrmnlWebApplicationFactory`).
- Add a setting to `DashboardOptions`, its rule to `DashboardOptionsValidator`, its line to
  `.env.example`, and its row to `docs/knowledge/running-in-docker.md` in the same change.
- `/data` is the canonical store: images and `metrics.jsonl`.
- C# naming: private instance fields start with `m_` (`m_logger`), private static fields with
  `s_` (`s_timeout`), and public members are PascalCase. Every C# file starts with the MIT header
  from `.editorconfig`.
- Tests use MSTest: `[TestClass]`, `[TestMethod]`, `Assert.*`, `[TestInitialize]` and
  `[TestCleanup]`, and names like `Workflow_DeviceSetup_ReturnsValidSetupResponse`.
- One logical change per commit. Commit messages describe intent, for example
  `feat(dashboard): add a clock card` or `fix(firmware): send the status field that setup needs`.

## Validation before you consider work done

```bash
./scripts/check.sh
```

This runs the organization tests and the .NET checks in `apps/server`, as
[docs/specs/quality-gates.md](docs/specs/quality-gates.md) requires. CI runs the same script on
every push and pull request.

## Key docs map

- [docs/guidelines.md](docs/guidelines.md): the seven project guidelines.
- [docs/README.md](docs/README.md): the map of the documentation.
- [docs/roadmap.md](docs/roadmap.md) and [docs/status.md](docs/status.md): planning and current
  state.
- [docs/development-workflow.md](docs/development-workflow.md): idea to release, step by step.
- [docs/adr/](docs/adr/): architectural decisions.
- [docs/specs/](docs/specs/): behavioral specs.
- [docs/knowledge/](docs/knowledge/): reference knowledge.
- [CONTRIBUTING.md](CONTRIBUTING.md): contribution conventions.
