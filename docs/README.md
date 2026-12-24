# KrZ-W/Radarr Documentation

Documentation for the KrZ-W fork of Radarr. For the high-level overview and
versioning scheme, see [`../FORK.md`](../FORK.md). For the release history, see
[`../CHANGELOG.md`](../CHANGELOG.md).

## User Guide

- **[User Guide](user-guide.md)** — task-oriented walkthroughs. Start here if you
  just want to *use* a feature ("make VFQ win over higher-quality English audio",
  "run the fork in Docker", "stop wrong-language files from importing").

## Feature Reference

One page per feature — what it does, why it exists, where to configure it, and the
exact behavior.

| Feature | Summary |
|---|---|
| [Custom Format Priority Mode](features/custom-format-priority-mode.md) | Per-CF "Priority" flag: language beats quality, with downgrade protection |
| [VFQ Audio-Title Detection](features/vfq-audio-title-detection.md) | "Audio Title" CF condition reads audio-track titles for content-based VFQ grading |
| [Import-time Enforcement](features/import-time-enforcement.md) | MinFormatScore + quality-profile Language enforced at import, not just grab |
| [Atomic Upgrade Imports](features/atomic-upgrade-imports.md) | Existing file survives unless the replacement import fully commits; failed upgrades restore everything |
| [Regional Language & Translations](features/regional-language-and-translations.md) | Regional title variants in search + regional ISO-code fallback |
| [User Alternative Titles & Translations](features/user-alternative-titles.md) | Bulk-import curated titles TMDB lacks: alt titles for parse/import matching plus regional translations the `OnePerRegion` search queries; both survive refreshes |
| [IMDb Title Provider](features/imdb-title-provider.md) | Downloads IMDb's alternative-title dataset on a schedule and feeds the missing French/Quebec titles into the user-titles pipeline automatically; no external scripts |
| [Configurable Indexer Cooldown](features/configurable-indexer-cooldown.md) | Editable indexer back-off/escalation schedule |
| [Audio Language Verification](features/audio-language-verification.md) | Whisper-backed audio language probe at import when tags contradict the claim / are unknown / would cause a rejection; verified languages outrank tags, outcome stored per track |
| [Audio Track Retag](features/audio-track-retag.md) | Post-import header-only `mkvpropedit` rewrite of the mistagged MKV audio-track language tags from the verification record; hardlink-aware modes, outcome stored per file, manual per-file command |
| [Grabbed Release Title](features/grabbed-release-title.md) | Stores the grabbed release title on the file and, opt-in, scores existing files by the best of their candidate titles (never lowering the total or priority score); naming unchanged, manual backfill |
| [Per-Profile Size Limits](features/profile-size-limits.md) | Each quality profile can override the min / preferred / max MB-per-minute size limits of any quality or group it contains; UI inputs in the profile editor, preferred clamped into the window, no migration |
| [Missing Items Only Indexers](features/indexer-missing-only.md) | Per-indexer option (Newznab / Torznab): releases from the indexer are rejected when they would only replace existing files, so it fills gaps but is never used for upgrades. |
| [Symlink Import Guard](features/symlink-import-guard.md) | Import candidates that are symbolic links are rejected on every import path (reason names the link target and, when known, the library file it is; a link to the movie's own current file counts as imported), hardlinks unaffected; setting on by default, off for rclone / debrid setups |
| [Completed Download Handling](features/completed-download-handling.md) | Stuck `ImportPending`/`ImportBlocked` items self-heal instead of stalling until a cleaner marks them failed |
| [Multi-Edition Movies](features/multi-edition.md) | Several editions (Theatrical, Extended, Director's Cut, ...) per movie, each its own row with its own profile, file and searches in the shared folder; releases route to the edition they name, `{Edition Name}` naming token, `edition`/`includeEditions` API; pilot |
| [Docker / GHCR Deployment](features/docker-deployment.md) | LinuxServer.io-style image published to GHCR |

## Maintainer

- **[Releasing](releasing.md)** — how to cut a versioned release (tag → image → GitHub release).

## Conventions used in these docs

- **"Grab time"** = when Radarr decides which release to download.
- **"Import time"** = when a downloaded file is evaluated and moved into the library.
  Several upstream checks only run at grab time; this fork adds import-time mirrors.
- **CF** = Custom Format.
