# Quality gates

Tracking issue: [#6](https://github.com/bradreimer/trmnl-byos-aspnet/issues/6).

## Purpose

This spec defines the checks that every check-in must pass, and how they're run. Before December
2026, CI let formatting failures and warnings through (`continue-on-error` and
`TreatWarningsAsErrors=false`). Now one script decides, and CI runs the same script.

## User story

As the maintainer, I want one command and one CI job to tell me whether a change meets my quality
expectations, so that nothing unformatted, unanalyzed, or untested reaches `main`.

## Goals

- One command, `./scripts/check.sh`, runs every check.
- CI runs the same command on every push and pull request, and a failure blocks the merge.
- New functionality can't be added without a unit test that exercises it.
- Formatting is decided by tools, not by opinion.

## Non-goals

- A code coverage percentage target.
- Comparing rendered images pixel by pixel. Renderer tests check the PNG header, determinism, and
  that every card draws with empty and full data.
- Checking the quality of prose. Review does that.

## Requirements

### One command

- `./scripts/check.sh` uses `set -euo pipefail`, so it stops at the first failing check.
- A check verifies and reports. It doesn't rewrite files, so the script gives the same result
  locally and in CI.
- The CI workflow runs `./scripts/check.sh` and nothing else that decides pass or fail. It uses
  the Node.js version in `.nvmrc` and the .NET SDK in `apps/server/global.json`.

### Organization and text

- The organization tests: `npm test` at the repository root.
- Text formatting, checked by an organization test: every text file ends with one newline, uses
  LF line endings, and has no trailing spaces. `.editorconfig` states the same rules for editors.

### Server checks, in `apps/server`

- `dotnet format --verify-no-changes` for formatting and code style, including the file header
  (IDE0073).
- `dotnet build` with warnings treated as errors. `Directory.Build.props` turns on nullable
  reference types, the .NET analyzers at the latest level, code style in the build, and XML
  documentation.
- `dotnet test` for the MSTest tests.
- Every C# project in `apps/server/src` has a test project of the same name with a `.Tests` suffix
  in `apps/server/tests`.
- Private instance fields start with `m_` and private static fields with `s_`, as `.editorconfig`
  states.

### Tests for new functionality

- A change that adds or changes behavior includes a unit test that fails without the change.
- A new endpoint gets an integration test through `WebApplicationFactory<Program>`.
- A new card is covered by the renderer tests, which draw every card in `CardRegistry.All`.
- A bug fix includes a regression test.

## Acceptance criteria

- `./scripts/check.sh` passes on a clean checkout of `main`.
- A file with trailing spaces or CRLF line endings fails a test that names the file.
- A C# file without the license header fails `dotnet format`.
- Removing a required step from `./scripts/check.sh` fails a test that names the step.
- A C# project without a matching test project fails a test that names the project.
- CI fails a push or pull request when `./scripts/check.sh` fails.

## Open questions

None.
