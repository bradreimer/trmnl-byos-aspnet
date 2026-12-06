# Contributing to the TRMNL BYOS server

Thanks for your interest in contributing. This server is maintained by one person as a hobby
project, for the TRMNL displays in one home.

## Before you start

For larger changes, such as a new source, a change to the firmware API, or a change to how screens
are drawn, open an issue first. It saves you from writing code that goes in a direction the
project doesn't want.

For small fixes, documentation, and tests, open a pull request directly.

## Project guidelines

Seven guidelines apply to every change. Read [docs/guidelines.md](docs/guidelines.md) first.

## How work flows

Idea → spec → work item → implementation → tests → documentation update → commit → release

1. **Spec.** A change that affects what a device shows, the firmware API, the workflow, or
   cross-cutting architecture needs a spec in [docs/specs/](docs/specs/) first.
2. **Work item.** Implementation-sized work is tracked as a [GitHub Issue](https://github.com/bradreimer/trmnl-byos-aspnet/issues). Use the User
   Story, Bug Report, or Feature Request template.
3. **Implementation.** Make small, focused commits with tests.
4. **Documentation.** Update [docs/status.md](docs/status.md) and the spec. Record a significant
   architectural decision as an ADR in [docs/adr/](docs/adr/), and lasting reference material in
   [docs/knowledge/](docs/knowledge/).

See [docs/development-workflow.md](docs/development-workflow.md) for details.

## Project organization

Every file has one correct place, and unit tests enforce it. Read
[docs/specs/project-organization.md](docs/specs/project-organization.md) before you add a file or
folder. If a test in `tests/organization/` fails, move the file or fix the document. Change the
rule only by updating the spec and the test together.

## Running the checks

You need Node.js 22 or later and the .NET 10 SDK.

```bash
./scripts/check.sh
```

To run the server while you work, with sample data:

```bash
cd apps/server
Dashboard__Demo=true dotnet run --project src/TrmnlByos
```

Then open the address it prints, and `/dashboards/home.png`.

## Code conventions

- Private instance fields start with `m_`, and private static fields with `s_`.
- Every C# file starts with the MIT header. `dotnet format` adds it.
- Tests use MSTest. Endpoints are tested through `WebApplicationFactory<Program>`, and cards
  through the renderer tests.
- A card reads only `DashboardData`. Calls to other services belong in a source.

## Making changes

A good pull request:

- Solves one problem.
- Makes the smallest reasonable change.
- Includes a unit test for new or changed behavior.
- Passes the formatting and analyzer checks.
- Doesn't bundle in an unrelated refactor.

## Pull requests

Explain what changed, why, and how you tested it:

```text
## Summary
Adds a clock card.

## Why
The kitchen TRMNL needs the time in large type.

## Testing
./scripts/check.sh
```

Reference the work item in the pull request body, for example `Closes #123`.

## Commit messages

Keep them short, and describe intent:

```text
feat(dashboard): add a clock card
fix(firmware): keep the upload flow for unmapped devices
docs(adr): record the metric storage decision
```

## Reporting bugs

Include what you expected, what happened instead, the steps involved, the device's model and
firmware version from the landing page, and the version from `/health`.

## License

The project is under the MIT License. By contributing, you agree that your contributions are
licensed under the same license. See [LICENSE](LICENSE).
