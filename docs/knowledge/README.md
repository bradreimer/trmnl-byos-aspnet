# Knowledge

Knowledge documents are reference material: how things are, what we learned, and facts the
project depends on. Examples are how a screen is drawn, and how to run the server on a home lab.

A knowledge document describes. It doesn't decide and it doesn't promise:

- If it records why a choice was made, it's an [ADR](../adr/README.md).
- If it states what a capability must do, it's a [spec](../specs/README.md).
- If it's work to do, it's a [GitHub Issue](https://github.com/bradreimer/trmnl-byos-aspnet/issues).

## Rules

- One topic per file, named `short-title.md` in lowercase with hyphens.
- Images live in `images/`. Every image is used by at least one document.
- Say where the knowledge came from and when, so a reader can judge how current it is.
- List every document in the index below.

## Index

| Document | What it covers | Source |
| --- | --- | --- |
| [running-in-docker.md](running-in-docker.md) | How to run the image, the tags, what's in `/data`, the health check, and every `.env` setting | Written for [#5](https://github.com/bradreimer/trmnl-byos-aspnet/issues/5) on 2026-12-06 |
| [running-on-a-home-lab.md](running-on-a-home-lab.md) | How to deploy on a home lab, move from the 2025 setup, push metrics, and show doorbell compliments | Updated for [#5](https://github.com/bradreimer/trmnl-byos-aspnet/issues/5) on 2026-12-06 |
| [dashboard-rendering.md](dashboard-rendering.md) | How a display poll becomes a 1-bit PNG, drawing for e-ink, and how to add a card | Read from the code for [#8](https://github.com/bradreimer/trmnl-byos-aspnet/issues/8) on 2026-12-06 |
