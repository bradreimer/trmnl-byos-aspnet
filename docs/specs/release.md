# Release

Tracking issue: [#11](https://github.com/bradreimer/trmnl-byos-aspnet/issues/11).

## Purpose

This spec states how a change becomes an image on the home server: which tags exist, what moves them,
and how the running server reports its version. It matches Floppy Schnauzer's release flow.

## User story

As the maintainer, I want every merge to main to build an image I can try, and a tag to publish a
version I trust, so that the home server runs a known version and I can roll back.

## Goals

- `edge` is the newest commit on `main`. `latest` is the newest release.
- A release can't come from a commit that's off `main` or that failed CI.
- The running server says which version it is.

## Non-goals

- Release notes generated from commits.
- Deploying to the home server automatically. The maintainer pulls the image.

## Requirements

### Images

- The image is `ghcr.io/bradreimer/trmnl-byos-aspnet`, built from `docker/Dockerfile` for
  `linux/amd64` and `linux/arm64`.
- `publish-image.yml` builds on every pull request without pushing. On `main`, it pushes
  `edge` and `sha-<commit>`, with the version `edge-<first 7 characters of the commit>`. It
  never pushes `latest`.
- `release.yml` runs for a tag `vMAJOR.MINOR.PATCH`. It refuses a commit that isn't on `main`
  or has no passing CI run, then pushes `MAJOR.MINOR.PATCH` and `latest`, with that version.

### The version

- The workflows pass the version as the `VERSION` build argument. The image sets
  `TRMNL_BYOS_VERSION` from it, and `/health` and the landing page report it. Outside an image,
  the version is `dev`.

### Health check

- The image has a `HEALTHCHECK` that runs `TrmnlByos healthcheck`: the server requests its own
  `/health` and exits 0 when the status is `ok`. The image has no curl.

### How to release

1. Merge the work to `main`, and wait for CI to pass.
1. Tag the commit and push the tag:

   ```bash
   git tag v0.2.0 && git push origin v0.2.0
   ```

1. On the home server, pull and restart, as [Running on a home lab](../knowledge/running-on-a-home-lab.md)
   shows.

## Acceptance criteria

- An organization test fails if `publish-image.yml` pushes `latest`, or if `release.yml` drops
  the `main` or CI check.
- `/health` reports `dev` in tests, and the image's version in a container.
- `docker ps` shows the container as healthy.

## Open questions

- The first tag will be `v0.2.0`, after this reorganization merges. The 2025 images were pushed
  as `latest` from every commit, without a version.
