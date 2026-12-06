# Copilot instructions for the TRMNL BYOS server

[CLAUDE.md](../CLAUDE.md) is the full guide. This file repeats the rules that matter most.

## Project guidelines

- Follow the seven guidelines in `docs/guidelines.md`.
- State intention and methodology plainly in every document and design.
- Server code is C# on .NET in `apps/server`. Drawing is SkiaSharp in the pure `TrmnlByos.Dashboard` project.
- Secrets come from environment variables, loaded from `.env`. Never commit a secret.
- New functionality needs a unit test, and every check-in passes formatting and the analyzers.

## Development workflow

- Follow spec-driven, work-item-driven development.
- Before a meaningful feature or behavior change, check the spec in `docs/specs/` and the work item in GitHub Issues.
- If no spec or work item exists, create one before you write code. Issues use the User Story, Bug Report, or Feature Request template in `.github/ISSUE_TEMPLATE/`.
- Keep the documentation in sync with implementation decisions, architecture changes, and progress.

## Required documentation artifacts

- `docs/knowledge/` for reference material: how things are and why.
- `docs/specs/` for behavioral intent and acceptance criteria.
- GitHub Issues for implementation-sized work items with a clear scope and test plan.
- `docs/adr/` for significant architectural decisions.
- `docs/roadmap.md` for release scope, and `docs/status.md` for current progress.
- `docs/guidelines.md` for the rules that apply to every change.

## Implementation expectations

- Make small, focused changes with tests.
- Keep the firmware contract in `docs/specs/firmware-api.md` stable. Everything else may change: no aliases or compatibility shims, and remove features nothing uses.
- A card is one class in `Cards/` and one line in `CardRegistry`. A source is one class in `Dashboard/Sources/` and one line in `AddDashboards`.
- Private instance fields start with `m_`, private static fields with `s_`. Tests use MSTest.
- Reference the work item in the commit body, for example `Closes #123`.
- Update `docs/status.md` and the relevant spec when progress changes.
- Put every file where `docs/specs/project-organization.md` says it belongs. The tests in `tests/organization/` enforce the layout.

## Validation

- Run `./scripts/check.sh` before you consider work complete.
