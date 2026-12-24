# Changelog

All notable **fork-specific** changes to KrZ-W/Radarr are documented here.
This changelog covers only what this fork adds on top of upstream Radarr — it does
**not** reproduce [upstream's own changelog](https://github.com/Radarr/Radarr/releases).

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this fork's versioning is described in [FORK.md](FORK.md#versioning):
`v<upstream-version>+krzw.<N>`.

## [Unreleased]

_Nothing yet._

## [v7.1.2.11103+krzw.3] — based on Radarr 7.1.2.11103

### Added

- **Missing Items Only indexers.** A per-indexer option (Newznab and Torznab, advanced, off by
  default) that keeps the indexer for filling gaps and rejects its releases when they would
  only replace existing files, in RSS and automatic searches alike; Interactive Search shows
  the rejection and still allows a manual grab. Stored as an indexer settings field, so it
  survives Prowlarr's application sync and needs no migration. See
  [docs/features/indexer-missing-only.md](docs/features/indexer-missing-only.md).

Container image: `ghcr.io/krz-w/radarr:7.1.2.11103-krzw.3`.

## [v7.1.2.11103+krzw.2] — based on Radarr 7.1.2.11103

### Changed

- **The image now reports the real version and runs as a production build.** Fork images used
  to report `10.0.0.x`, the placeholder in upstream's source, and a major version of 10 or more
  makes Radarr treat itself as an unofficial development build. The build now stamps the
  upstream version the fork is based on (`7.1.2.11103`), as upstream's own CI does. What changes:
  - **container logs are cleansed of secrets** (API keys, passkeys, passwords) like the log
    files already were; a development build wrote them to the console unredacted;
  - **HTTP redirects are followed by default**, so requests no longer fail with *Server
    requested a redirect ... while in developer mode*;
  - error reporting and analytics are no longer forced on (see the next point).
- **Analytics and error reporting to the upstream project are off in the image**
  (`RADARR__LOG__ANALYTICSENABLED=false`): a fork build should not report its errors to
  upstream. The variable overrides `config.xml`; set it to `true` in the container
  environment to hand control back to *Settings → General → Analytics*.
- **Updates are declared as managed by the image.** A `package_info` file makes
  *System → Status* show the fork version (`7.1.2.11103-krzw.2`, package author `KrZ-W`) and
  *System → Updates* point at the image instead of offering the built-in updater, which
  could otherwise have installed an upstream build over the fork.
- **Image layout:** the binaries live in `/app/bin` instead of `/app` (the only layout in
  which `package_info` is read). Volumes, ports and environment are unchanged; only something
  that calls `/app/Radarr` or `/app/ffprobe` directly needs the new path.

Container image: `ghcr.io/krz-w/radarr:7.1.2.11103-krzw.2`.

## [v7.1.2.11103+krzw.1] — based on Radarr 7.1.2.11103

Moves the fork onto upstream Radarr **7.1.2.11103** (from `6.4.4.10685`). All fork features
carry forward; the points below are what changed on the fork's side because of the move.

### Changed

- **Based on upstream Radarr 7.1.2.11103**, merged into the aggregate (not rebased: see
  [docs/releasing.md](docs/releasing.md#after-moving-onto-a-newer-upstream)). Upstream now targets
  .NET 10 and node 24, and requires PostgreSQL 15+ where PostgreSQL is used.
- **Migration numbering: upstream's `243_mediainfo_multiple_streams` is `250` here.** The fork
  already uses 243 to 249, so a fork database would have skipped upstream's 243. The migration
  itself is unchanged: it rewrites every file's media info into per-stream arrays.
- **Import scoring combines upstream's renamed file name with the grabbed-release-title ladder.**
  Upstream 7 scores a file being imported with the name it will have in the library instead of
  the name it has in the download folder. The fork keeps its title ladder on top of that name
  (`LocalMovieCustomFormatCalculationService`), so the score at import is now the score the file
  gets once imported. A format that only the download-folder file name satisfied no longer counts
  at import, and upstream's rejection *Not a Custom Format upgrade after rename* applies. See
  [Grabbed Release Title](docs/features/grabbed-release-title.md#import-scoring-on-radarr-7).
- **`{Custom Formats}` in file names at import** is rendered from the formats of the file as it
  will be stored (scene name, then original path, then library name), the same list *Rename
  Files* computes afterwards. Before, the download-folder file name also counted for that token.
- **Audio Title condition reads upstream's per-stream titles.** Upstream 7 stores a title per
  audio stream, so the fork's own `audioTitles` capture and its re-probe trigger are gone. Files
  not yet re-probed after the upgrade keep matching through the list the fork stored before.
- Image: `dotnet/sdk:10.0` build stage, `dotnet/runtime-deps:10.0-noble` runtime (Ubuntu 24.04;
  Microsoft publishes no Debian images for .NET 10), `node:24` frontend stage. Upstream's bundled
  ffprobe is used; `ffmpeg` and `mkvpropedit` still come from the distribution.
- `openapi.json` regenerated on the new base (175 paths).

### Removed

- `MediaInfoModel.AudioTitles` as a probed field, and the "probed before audio titles were
  captured" re-probe rule (superseded by upstream, see above).

Container image: `ghcr.io/krz-w/radarr:7.1.2.11103-krzw.1`.

## [v6.4.4.10685+krzw.7] — based on Radarr 6.4.4.10685

### Fixed

- **Multi-edition: opening Manage Files or the import dialog from an edition row no longer
  counts as picking that row.** `GET /api/v3/manualimport?movieId=` used `movieId` as the
  edition override, so every file listed for an edition row bypassed the edition gate in the
  preview. `movieId` now only scopes the listing; a new `editionOverride` query parameter
  (default `false`) carries an explicit pick, exactly like the reprocess `POST`.
- Multi-edition: the import edition gate, the manual-import router and the IMDb/title lookups
  fetch a title's sibling rows through the row they already hold (one query) instead of
  re-reading the row by id first.
- `openapi.json` regenerated from the built API: it now describes the fork's endpoints
  (editions, edition audit and catalog, move file, user titles, IMDb title provider, scene
  mapping import) and the fork's extra fields.

### Changed

- Image: the frontend build stage moves from `node:20.11.1` to `node:20.19.5` ahead of the next
  upstream rebase (current upstream lockfiles require node 20.19+; the Prowlarr fork's
  2.7.0 rebase failed on the old pin).
- CI: `docker-image.yml` builds only `personal/**`; topic-branch pushes no longer publish
  `:<branch>` / `sha-` images (use *Run workflow* on a branch when one is needed).

## [v6.4.4.10685+krzw.6] — based on Radarr 6.4.4.10685

### Fixed

- **Audio Language Verification read an Id-only profile on most import paths (Sonarr F11b
  ported).** `Movie.QualityProfile` comes hydrated only from `MovieRepository.All()`; `Get`,
  `FindByTitles` and the paged queries join the row through Dapper and bypass
  `QualityProfileRepository.Query`, so the format items had no `Specifications`: the
  custom-format half of the fast path was always false and the expected-language list from
  custom formats was empty. Masked on radarr-fr by the profile *Language* column (a profile set
  to *Any* relying on a language format alone would never have probed). The augmenter now
  resolves the profile through `IQualityProfileService.Get`. Tests: joined Id-only profile still
  probes with the Contradiction trigger, language-free profile still skips, service fallback.

## [v6.4.4.10685+krzw.5] — based on Radarr 6.4.4.10685

### Fixed

- **Symlink Import Guard: every import path now refuses a symbolic link, and a link to the
  movie's own file counts as imported.** Incident 2026-11-02 on this stack: a single-movie
  seed payload that the seed pipeline had replaced by a link into the library was imported
  **as a 130-byte symlink** into the library. The decision spec was the only check, and the final
  Manual Import step (`ManualImport` command, UI or API) builds approved decisions without
  running the specs; a payload relinked between the decision and the copy slipped past it too.
  - One shared `SymlinkImportGuard` now backs three layers: the spec, a gate in
    `ImportApprovedMovie.Import` (the funnel every entry point uses: completed download handling,
    *Downloaded Movies Scan*, library rescan, Manual Import) and a last check in the file mover right
    before the transfer, which throws `SymlinkImportSourceException` ("Failed to import …").
  - The reason now says what the link resolves to: `SourceIsSymlinkToLibraryFile` (… *which is
    already the library file of* `<Title (Year)>`) or `SourceIsSymlinkToCurrentFile` (… *the current
    file of this movie*); unknown targets keep `SourceIsSymlink`.
  - Queue items whose payload is a link to **that same movie's current file** no longer sit in
    *Import Pending* / *Import Blocked* forever: completed download handling marks the download
    imported (download history row, `DownloadCompletedEvent`, client removal per settings) and
    logs once at Info. Links to another movie's file stay blocked with the new, explicit reason.
  - Docs: `docs/features/symlink-import-guard.md` (layers, reasons table, already-imported rule).

## [v6.4.4.10685+krzw.4] — based on Radarr 6.4.4.10685

### Added

- **Runtime-aware editions.** A per-title *edition catalog* of cut runtimes, filled from IMDb
  (per-cut runtimes from imdb.com's GraphQL endpoint), Wikidata (labelled durations), the
  TMDb runtime, confirmed library files and user entries (migration 249). Matching allows a
  configurable tolerance (default 3 min) and PAL speed-up.
  - **Audit v2**: `GET /api/v3/edition/audit` covers every default-row file and gives a
    runtime verdict (`consistent`, `tagOnly`, `runtimeOnly`, `conflict`, `pal`,
    `checkIdentification`); `POST /api/v3/edition/audit/apply` creates the edition row,
    records the runtime and moves the file. New page *Movies › Edition Audit*.
  - **Import**: a tagged file whose runtime matches another cut is rejected; an untagged
    file whose runtime matches a sibling edition's expected runtime is moved to that edition
    (setting, on by default) or rejected.
  - Edition rows carry an **expected runtime**, pre-filled from the catalog in Add Edition.
  - `GET/POST/DELETE /api/v3/edition/catalog`, catalog export/import between instances,
    `RefreshEditionCatalog` command (queued after every movie refresh), health check when
    IMDb keeps failing, four settings under *Media Management › Editions*.
  See [docs/features/multi-edition.md](docs/features/multi-edition.md#runtime-and-the-edition-catalog).
  IMDb's endpoint is undocumented and its data is for personal, non-commercial use; the
  provider can be switched off.

Container image: `ghcr.io/krz-w/radarr:6.4.4.10685-krzw.4`.

## [v6.4.4.10685+krzw.3] — based on Radarr 6.4.4.10685

### Added

- **Edition audit and move-file-to-edition.** `GET /api/v3/edition/audit` classifies every
  default-row file that carries an edition (Plex tag or parsed release edition) as `cut`,
  `theatrical`, `variant` or `unrecognised`, with the matching preset and any edition row
  that already claims it. `POST /api/v3/edition/movefile` and a new button in the movie
  page's *Editions* box move an existing file (and its extras) to another edition of the same
  movie and queue its rename. Presets gain Assembly Cut, Restored and a bare `directors`
  alias. See [docs/features/multi-edition.md](docs/features/multi-edition.md#existing-files-audit-and-move-to-an-edition).

Container image: `ghcr.io/krz-w/radarr:6.4.4.10685-krzw.3`.

## [v6.4.4.10685+krzw.2] — based on Radarr 6.4.4.10685

### Added

- **Multi-Edition Movies** (pilot, slice 1; see [docs/features/multi-edition.md](docs/features/multi-edition.md)).
  A movie can hold several *editions* (Theatrical, Extended, Director's Cut, Unrated, Final
  Cut, Ulysses Cut, IMAX, Criterion, Remastered, ... or a custom name), each a Movie row of
  its own with its own monitored flag, quality profile, file, history and searches, sharing
  the default edition's TMDb metadata and movie folder. Releases route to the edition whose
  name or alias they carry (spelling-insensitive, an exactly named edition wins over a
  containment match); the default edition refuses releases that belong to a sibling edition,
  an edition accepts only its own or, opt-in, untagged ones; a download stays with the
  edition it was grabbed for even when the client, folder or file name drops the edition.
  Each edition sees only its own file in the shared folder (rescans, Manage Files, extras),
  the default row cannot be deleted while it has editions, and moving it moves the family.
  New naming token `{Edition Name}` (empty on the default edition; recommended
  `{Movie Title} ({Release Year}) {edition-{Edition Name}} {Quality Full} {Custom Formats}`,
  refused in the folder format); the parser learns `Ulysses Cut`, `Criterion` /
  `Criterion Collection` and the Plex `{edition-X}` file tag. API: `edition`,
  `editionParentId`, `editions` on movie resources, `includeEditions` (default `false`) on
  `GET /api/v3/movie` and `GET /api/v3/calendar`, `POST /api/v3/movie` with an `edition`
  object adds an edition to an existing movie, `PUT` may rename it but not move it, webhook
  `movie.edition`. UI: edition badge everywhere a movie title links, *Editions* box and
  *Add Edition* modal on the movie page, edition fields in the edit modal, `{Edition Name}`
  in the naming modal. Migration 248 (`Movies.Edition`, `EditionAliases`,
  `EditionAcceptUntagged`; unique index `(MovieMetadataId, Edition)` replaces the one on
  `MovieMetadataId`). Known limitation: RSS routes untagged releases to the default edition
  only; accept-untagged editions are filled by their own automatic and interactive searches.

Container image: `ghcr.io/krz-w/radarr:6.4.4.10685-krzw.2`.

## [v6.4.4.10685+krzw.1] — based on Radarr 6.4.4.10685

### Changed

- **Rebased onto Radarr 6.4.4.10685** (from 6.3.0.10514; 69 upstream commits). All fork
  features are unchanged, the fork's database migrations (243-247) are unaffected, and
  the fork commit hashes cited in `docs/features/*.md` were refreshed. Conflicts and
  adaptations:
  - `package.json` and `yarn.lock` now match upstream exactly (webpack 5.105.2,
    webpack-cli 5.1.4). The webpack 5.104.1 / webpack-cli 6 bump and the `packageManager`
    line that the regional-translations commit had carried are dropped.
  - Manual Import keeps upstream's new language validation ahead of the fork's
    grabbed-release-title custom format scoring, so language-based custom formats such as
    VF/VFQ still see the final languages.
  - The IMDb title dataset health check passes upstream's new `HealthCheckReason` (two fork
    values with explicit numbers), and a fork test now hands `DelaySpecification` a
    `ReleaseDecisionInformation`, which upstream started dereferencing.
- **Upstream: Trusted Networks** (*Settings → General → Security*). Forwarded headers are
  now honoured only from the configured networks; upstream no longer trusts every private
  or link-local range as a proxy. **Behind a reverse proxy with Authentication Required set to "Disabled
  for Local Addresses", add the proxy's network here, or LAN users get a login prompt.**
  Restart after changing it.
- **Upstream: Allowed Hosts** (opt-in hostname validation against DNS rebinding), plus a
  health warning while it is unset and authentication is not fully enabled. If you set it,
  list every name clients use, including the container name Prowlarr calls. Restart after
  changing it.
- **Upstream behaviour changes worth checking after deploy:**
  - Download-client items that cannot be parsed now stay in the queue with a warning
    instead of disappearing; check that no external queue cleaner treats them as failed.
  - Pushed releases and automatic (not user-invoked) search results are held back while
    a pending release already exists for the movie.
- **Other upstream fixes:** already-imported seeding torrents are mapped from history,
  and re-grabbing an imported torrent re-imports it; a warning is logged when hardlinking
  fails and the import falls back to copying; bulk database updates run in a transaction;
  invalid languages are ignored in Manual Import; zip-slip guard on archive extraction;
  new RQBit download client, movie filter by file quality and page-header search by original title;
  frontend dependency security bumps.

Container image: `ghcr.io/krz-w/radarr:6.4.4.10685-krzw.1`.

## [v6.3.0.10514+krzw.14] — based on Radarr 6.3.0.10514

### Added

- **Symlink Import Guard** (same change as Sonarr `v4.0.19.2979+krzw.25`). New import
  specification `NotSymlinkSpecification` rejects any import candidate whose source file is a
  symbolic link, with the permanent rejection reason `SourceIsSymlink` and the message
  `Source is a symbolic link → <resolved target>`; each rejection is logged at Warn with the
  link and its target. Applies to completed download handling, the Downloaded Movies Scan
  command, the Manual Import listing and re-evaluation, and library rescans of untracked files.
  Hardlinks are not affected, and only the file itself is checked (no real-path rule, so
  in-folder Manual Import of real files is unchanged). Controlled by the new advanced Media
  Management setting **Reject Symbolic Links as Import Sources** (`rejectSymlinkImportSources`),
  **on by default** in this fork; turn it off for rclone / debrid setups whose downloads
  legitimately arrive as links. Motivated by the 2026-10-04 Sonarr incident where seed
  symlinks from a shared download folder were imported as upgrades and the files they pointed
  at were deleted (upstream sizes a link by its target and the Mono disk provider recreates the
  link instead of copying bytes). New `IDiskProvider.GetSymbolicLinkTarget` resolves relative,
  chained, broken and looping links.
  Docs: [docs/features/symlink-import-guard.md](docs/features/symlink-import-guard.md).

## [v6.3.0.10514+krzw.13] — based on Radarr 6.3.0.10514

### Added

- **Per-Profile Size Limits** (port of the Sonarr feature). Each item of a quality profile (a
  quality row or a group row) can now override the global Quality Definition size limits with
  its own `minSize`, `preferredSize` and `maxSize` in MB per minute (`/api/v3/qualityprofile`
  items; three inputs per row in the profile editor). `null` inherits the global value;
  `maxSize: 0` means unlimited in that profile. Resolution per field is
  *member override → group override → global definition*, and the effective preferred size is
  clamped into the effective `[min, max]` window so the release ordering can never prefer a size
  the size check rejects, even after the global definitions change. Used by the grab-time size
  check (`AcceptableSizeSpecification`) and the release ordering's preferred-size comparison,
  both times the movie runtime. Validation bounds every override to 0..2000 MB/min, checks
  `min ≤ preferred ≤ max` among the values set on the same item, and refuses an inverted
  effective `min`/`max` window with a message naming where each value came from. Moving a
  quality into a group in the editor clears its own overrides. Items are embedded JSON, so
  there is no migration and untouched profiles serialise unchanged.
  Docs: [docs/features/profile-size-limits.md](docs/features/profile-size-limits.md).

## [v6.3.0.10514+krzw.12] — based on Radarr 6.3.0.10514

### Added

- **Grabbed Release Title.** New nullable `MovieFiles.GrabbedReleaseTitle` column (migration
  247), filled at import from the `SourceTitle` of the `grabbed` history row of the download
  that produced the file, and exposed read-only as `grabbedReleaseTitle` on
  `GET /api/v3/moviefile`. Titles are sanitised before storing — some trackers publish a whole
  description block as the release title, so only the first non-empty line is kept, trimmed,
  with internal whitespace runs collapsed. Manual imports without a download id store nothing.
- **Score Files by Grabbed Release Title** (Settings → Media Management → *File Management*,
  advanced, **off by default**; `scoreFilesByGrabbedReleaseTitle` on
  `/api/v3/config/mediamanagement`). With it on, every upgrade decision that scores the
  *existing* file re-scores it under the grabbed release title, the scene name and the original
  file name, and keeps the best candidate. Selection is **Pareto over (priority score, total
  score)**, not a plain maximum: a candidate is only eligible if it lowers neither score, and
  ties keep the title in use today — so enabling the setting can never lower a file's score,
  including the priority score that [Custom Format Priority
  Mode](docs/features/custom-format-priority-mode.md) compares before quality. Only the release
  title varies between candidates; release group, languages, quality, size, indexer flags,
  edition, audio titles and file name are taken from the file. Applied at
  `UpgradeAllowedSpecification`, `UpgradeDiskSpecification`, `DelaySpecification`, the import
  `UpgradeSpecification`, the manual-import listing and `MovieFileResource`. **Naming is the only
  deliberate exclusion**: `FileNameBuilder` keeps rendering `{Custom Formats}` through the old
  ladder (carried at import on the new `LocalMovie.NamingCustomFormats`), so switching the setting
  on never proposes a rename. Everywhere else a file's custom formats *are* those of its
  highest-scoring candidate title, so with the setting on the custom format list **and** the score
  reported on webhooks, Discord, custom scripts, the import script decider, the manual-import UI
  and the `downloadFolderImported` history row all follow the scoring ladder and stay consistent
  with each other; with the setting off nothing changes at all. Expect the intended behaviour
  change: a better-scoring existing file can now block upgrades that used to be allowed.
- `AggregateReleaseInfo` now runs at `Order => 0`, ahead of every other import aggregator, so the
  grabbed release title is always populated before anything scores the `LocalMovie` — notably
  `AggregateLanguage` and the [audio language
  verification](docs/features/audio-language-verification.md) probe, whose rejection predictor now
  scores through the same ladder as `MinimumCustomFormatScoreSpecification` and no longer fires an
  unnecessary Whisper probe for a file the grabbed title has just lifted above `MinFormatScore`.
- **`BackfillGrabbedReleaseTitles` command** (`POST /api/v3/command`), manual and idempotent,
  to fill the column for files imported before it existed. Matching uses the
  `downloadFolderImported` row whose `Data["fileId"]` is the movie file id as an exact oracle;
  a file whose own import row carries no download id was imported manually and is **skipped**
  rather than matched by time (measured on the reference library, pure time proximity
  mis-attributed 39 of 2,322 files, 38 of them exactly this case). Only files with no
  `fileId`-bearing import row fall back to the closest download-id-bearing import within 6
  hours. History is loaded once and writes are batched; the run logs
  `scanned / set / no-import-event / no-download-id / no-grab / unchanged`.

### Fixed

- **`DelaySpecification` no longer scores the existing movie file with a null `Movie`.** It was
  the only file-custom-format call site that never populated `MovieFile.Movie`, which the
  repository does not populate either.
- **Manual import preview no longer computes custom formats from a stale file.** `ReprocessItem`
  parsed them before `Augment`, when `SceneName` and `Release` are still null, so the preview's
  accept/reject used a custom format list that did not match the file it was previewing.

## [v6.3.0.10514+krzw.11] — based on Radarr 6.3.0.10514

### Added

- **Audio Track Retag: remux of non-MKV files.** New advanced setting **Non-MKV Files**
  (*Skip*, the default, unchanged behaviour: record `skipped-container` / *Remux to MKV then
  retag*) next to *Hardlinked Files*, on `/api/v3/config/mediamanagement` as
  `audioTrackRetagNonMkvMode` (`skip` / `remuxToMkv`). With *Remux* selected, a mistagged
  MP4/M4V/AVI (a verification record with at least one mismatched track) is **stream-copied**
  by the bundled `ffmpeg` (the same binary and process runner the verification clip extractor
  uses) into `<stem>.krzw-remux.tmp.mkv` in the same directory, with the corrected language
  of each mismatched audio track written in the same pass (`-map` per stream, `-c copy`,
  `-metadata:s:a:N language=<ISO 639-2>`, never a re-encode, no second `mkvpropedit` pass).
  Every video, audio, subtitle and attachment stream is kept; only streams Matroska cannot
  carry (MP4 timed text, `eia_608`, `xsub`, teletext, timecode/data) are dropped and logged;
  audio/video streams are never dropped, so a file ffmpeg refuses ends as `failed` with the
  ffmpeg stderr tail, never a half-converted library file. Free space for the full source
  size is checked first; the run is bounded by 10 × the verification *Timeout* (default 20
  min, floor 10 min). The result is verified with ffprobe (stream count, duration within 1 s
  of the source, requested tags present), then the source is parked as `.krzw-remux.bak`,
  the temp moved to `<stem>.mkv`, the backup deleted, and the file record updated
  (`RelativePath`/`Path` with the new extension, `Size`, `MediaInfo`, `Languages` by the
  existing reconcile rule) with `result = done`, `remuxed = true`,
  `originalContainer = "<ext>"`. The renamer's `MovieFileRenamedEvent + MovieRenamedEvent` are raised so history,
  notifications (*On Rename*: webhook / cross-seed, Plex / Jellyfin / Emby library updates),
  extras and metadata see the new path. Any failure deletes the temp, restores the original
  from the backup when one was made, and records `failed`. A remux writes a brand-new file
  (link count 1) and only removes the library's own directory entry, so a hardlinked
  non-MKV source is remuxed whatever *Hardlinked Files* says and the seed keeps its bytes.
  The manual `RetagAudioTracks` command honours the setting.

### Changed

- Docs: the Audio Track Retag page and the FORK.md issue index now also cross-reference
  upstream [Radarr#6072](https://github.com/Radarr/Radarr/issues/6072) (open, retag
  downloaded files) and [Radarr#1976](https://github.com/Radarr/Radarr/issues/1976) (closed,
  wipe embedded file properties). Docs only.

Container image: `ghcr.io/krz-w/radarr:6.3.0.10514-krzw.11`.

## [v6.3.0.10514+krzw.10] — based on Radarr 6.3.0.10514

### Fixed

- **Audio Track Retag: languages of unprobed tracks.** The verification record only covers the
  tracks the trigger probed (*Unknown* probes just the `und` tracks, *positive verification*
  just the expected-language ones). The post-retag reconciliation of `MovieFile.Languages` now
  counts every stream the record does not cover as its post-edit tag language, so an unprobed
  English track next to a rewritten one keeps English in the list. A test cross-checks the
  20-pair ISO 639-2 bibliographic table (the complete set the standard defines) against the
  file-naming map.

Container image: `ghcr.io/krz-w/radarr:6.3.0.10514-krzw.10`.

## [v6.3.0.10514+krzw.9] — based on Radarr 6.3.0.10514

### Fixed

- **Audio Track Retag follow-ups.**
  - The ISO 639-2 code written to the track was picked by a reverse lookup of the file-naming
    B/T map, which has several bibliographic keys per language (`ger`/`gsw` → `deu`) and no
    defined order, so German could be written as `gsw`. The planner now has an explicit table
    of the 20 standard terminology→bibliographic pairs (`deu`→`ger`, `fra`→`fre`, `ces`→`cze`,
    `nld`→`dut`, `ell`→`gre`, `ron`→`rum`, `slk`→`slo`, `zho`→`chi`, ...), falling back to the
    terminology code; every pair is unit-tested.
  - The post-edit check indexed `MediaInfo.AudioLanguages`, which drops untagged streams, with
    the record's stream index over *all* audio streams; an untagged track ahead of the edited
    one shifted the comparison. It now reads one entry per stream through the same layout
    reader the verification feature uses.
  - `MovieFile.Languages` is no longer rebuilt from raw tags after a retag (that could introduce
    `Unknown` for an `und` track and drop the verified language of a track that had no ISO
    code). It is reconciled with the verification result: import languages, rewritten tracks
    counted as their detected language, `Unknown` never added; for the common case the list is
    unchanged by the retag.
  - When the platform cannot report a link count (non-Linux builds) and the import did not
    record a hardlink transfer, *Skip* mode now records `skipped-hardlinked` with
    `link count unavailable` instead of assuming the file is not linked; the manual command
    behaves the same.
  - The non-atomic fallback of *Copy then retag* (no `rename(2)`) no longer deletes the library
    file before moving the copy in: it parks the original as `.krzw-retag.bak`, moves the copy
    in, then drops the backup, and restores the original if the move fails.
  - Docs: the `tracks` field is documented as the planned edits (always recorded), the
    `skippedTracks` addition is documented; the new `en.json` keys are in alphabetical position.

Container image: `ghcr.io/krz-w/radarr:6.3.0.10514-krzw.9`.

## [v6.3.0.10514+krzw.8] — based on Radarr 6.3.0.10514

### Added

- **Audio Track Retag.** The follow-up to Audio Language Verification: after a successful
  import of a new download, the MKV audio tracks whose verified language differs from their
  tag (detection at or above the verification threshold) get a header-only
  `mkvpropedit --edit track:aN --set language=<ISO 639-2>` edit, so Plex/Jellyfin/Bazarr read
  the right language; the file is re-probed and `MediaInfo`/`Languages` updated. Two advanced
  settings under *Audio Language Verification*: **Retag Audio Tracks** (default off) and
  **Hardlinked Files** = *Skip* (default) / *Copy then retag* (temp copy in the same folder,
  free-space check, retag the copy, atomic rename; the seed keeps its bytes) / *Retag in place*
  (a seeding torrent will fail hash checks). Outcome persisted as `MovieFile.AudioTrackRetag`
  (migration 246: `{mode, result: done|skipped-hardlinked|skipped-container|failed, tracks,
  skippedTracks, at, error}`), `done` is final; never on rescan/refresh/media-info update;
  non-MKV files untouched. Manual per-file command `RetagAudioTracks {movieFileId}`, no
  library-wide task. `mkvpropedit` bundled in the image (only that MKVToolNix binary is kept)
  and resolved like `ffmpeg`. New `IDiskProvider.GetHardLinkCount` (Linux `stat`), import
  transfer mode recorded on `LocalMovie` as the fallback hardlink hint. Docs:
  [features/audio-track-retag.md](docs/features/audio-track-retag.md).

### Changed

- Docs: the Audio Language Verification page and the FORK.md issue index now cross-reference
  upstream [Radarr#11385](https://github.com/Radarr/Radarr/issues/11385) (open),
  [Sonarr#8453](https://github.com/Sonarr/Sonarr/issues/8453) and
  [Sonarr#7523](https://github.com/Sonarr/Sonarr/issues/7523) (not planned). Docs only.

Container image: `ghcr.io/krz-w/radarr:6.3.0.10514-krzw.8`.

## [v6.3.0.10514+krzw.7] — based on Radarr 6.3.0.10514

### Fixed

- **Audio Language Verification follow-ups.**
  - Settings saved through the API were written with the process culture, so in a
    comma-decimal locale (the image runs with `LANG=fr_FR.UTF-8` and real globalization) the
    confidence threshold was stored as `0,75`, read back as the `0.85` default and could
    never be changed. `ConfigService.SaveConfigDictionary` now writes and compares values
    with `InvariantCulture`; the threshold getter also accepts a value an older build wrote
    in the current culture. No other fork setting is a double.
  - Failed probes were cached for 12 hours like successes, so a download imported while
    Whisper was down was not re-probed on retry. Failures now expire after **15 minutes**.
  - The augmenter's history lookup ran outside its error handling; the whole augmenter is
    now guarded, so any exception logs one warning and the import falls through to the
    existing evidence.
  - *Timeout* is now a per-track **total**: the clip extraction gets at most a third of it
    and the detector call whatever is left, so a track can never take longer than the
    setting (it used to be two separate budgets). UI help text and docs updated.
  - The clip extractor reads the clip and locates the bundled `ffmpeg` through the disk
    provider, and its failure paths (ffmpeg missing, non-zero exit, timeout → process
    killed, temp file always deleted) are unit-tested.

Container image: `ghcr.io/krz-w/radarr:6.3.0.10514-krzw.7`.

## [v6.3.0.10514+krzw.6] — based on Radarr 6.3.0.10514

### Added

- **Audio Language Verification.** Settings → Media Management gains an advanced
  *Audio Language Verification* section (Enable, Whisper Endpoint, Confidence Threshold
  `0.85`, Clip Offset `300` s, Clip Length `30` s, Verify Tagged Tracks `Never` / for
  release groups / `Always`, Timeout `120` s). At import, when a download's audio-track
  language tags contradict the language claimed by the release name, folder, download
  client or grab history, are `und`/missing, or would get the file rejected by the
  import-time Language / MinFormatScore checks, a 30 s clip of each suspicious track is
  sent to a self-hosted [whisper-asr-webservice](https://github.com/ahmetoner/whisper-asr-webservice)
  (`POST /detect-language`); a detection at or above the threshold outranks the MediaInfo
  tags. One probe per distinct track layout per download (season packs / multi-file packs
  reuse it). The per-track outcome is stored on `MovieFile.AudioLanguageVerification`
  (migration 245, exposed read-only on `/api/v3/moviefile`) for the planned *Audio Track
  Retag* feature; rescans and media-info refreshes never re-probe or rewrite it. Files are
  never modified. A language rejection after a probe now reads "… Audio verified: no French
  track (detected en 0.97, en 0.94)". Any probe failure (endpoint down, timeout, ffmpeg
  error) logs one warning and the import proceeds exactly as before. Profiles with
  Language = *Any* and no language custom format never probe. Replaces the detection half
  of the external `frtag_rescue.py`. Image: `ffmpeg` is now symlinked into `/app` next to
  `ffprobe`. Docs:
  [features/audio-language-verification.md](docs/features/audio-language-verification.md).

Container image: `ghcr.io/krz-w/radarr:6.3.0.10514-krzw.6`.

## [v6.3.0.10514+krzw.5] — based on Radarr 6.3.0.10514

### Added

- **IMDb Title Provider.** Settings → Metadata gains an *IMDb Title Provider* section
  (Enabled, Regions `CA,FR`, Languages `fr`, Refresh Interval 7 days). A new scheduled
  task `ImdbTitleDatasetRefresh` downloads IMDb's `title.akas` dataset (conditionally on
  ETag / Last-Modified), streams the rows for the configured regions/languages into a
  local `imdb-akas.db` index (atomic replace, previous index kept on failure) and then
  adds every title a movie is missing as a user alternative title **and** a user
  translation through the existing import service. New movies are synced on
  `MovieAddedEvent` and after each metadata refresh. Region is stored only when its tag
  is in Regional Translation Variants (`CA` → `fr-ca`, `FR` → bare `fr`); rows whose
  attributes say `literal` are skipped. A health check warns while the feature is on but
  the index is missing or older than twice the interval. Replaces the external
  `build_index.py` / `title_sync.py` / `title_webhook.py` feeder. Docs:
  [features/imdb-title-provider.md](docs/features/imdb-title-provider.md).

Container image: `ghcr.io/krz-w/radarr:6.3.0.10514-krzw.5`.

## [v6.3.0.10514+krzw.4] — based on Radarr 6.3.0.10514

### Changed

- Docs: every feature page gains an **Upstream** section cross-referencing the Radarr
  issues it addresses, is adjacent to, or was declined as, and FORK.md gains an index table of
  those issues so people arriving from upstream can find the corresponding patch. Docs only.

Container image: `ghcr.io/krz-w/radarr:6.3.0.10514-krzw.4`.

## [v6.3.0.10514+krzw.3] — based on Radarr 6.3.0.10514

### Fixed

- **Atomic upgrade imports: same-name upgrades no longer lose the new subtitles/NFO.**
  The old file's extras are recycled by an *asynchronous* handler of the delete event,
  which the fork fires moments before the replacement's extras are imported under the same
  names; when the import won the race the fresh `Movie.en.srt` was recycled and its DB row
  left stale. The handler now skips any path already owned by another file of the movie.
  Also: import scripts get `Radarr_DeletedPaths` & co. again (the list was only filled after
  the script had run), and a stale `*.krzw-upgrade-bak` from an interrupted run is sent to
  the recycle bin instead of being deleted permanently.
- **Indexer cooldown: custom schedules survive housekeeping and bad input is rejected.**
  The daily "fix future status times" housekeeper bounded `DisabledTill` with the default
  table, clipping any custom period above 60× the default at that level (e.g. `0,120`
  fell back to 60 minutes on restart). It now uses the configured schedule. The setting is
  validated on save (whole non-negative minutes) instead of silently falling back to the
  default on negatives, decimals or text; parsing lives in one `IndexerCooldownPeriods`
  class shared by the status service, the housekeeper and the validator.
- **Regional translations: deterministic titles everywhere, and Discover no longer 500s.**
  Every TMDB translation is region-tagged (`fr-FR`, `fr-CA`, `en-US`, …), so a movie has
  several rows per language. The movie, collection, lookup and import-list API endpoints
  still took the first row in DB order for the UI title; they now apply the same
  variants-list preference as renaming and NFO metadata, and so does the per-language
  title kept for `Standard`-mode searches. The import-list (Discover) endpoint built a
  strict dictionary keyed by movie and threw on the duplicate key whenever any library
  movie had two rows in the configured language.
- **Audio Title: MediaInfo schema revision no longer collides with upstream.** The fork
  had bumped the revision 14 → 15 for `AudioTitles`; upstream's own next bump would have
  reused 15 and fork-probed files would never re-probe for it. The revision is back at
  upstream's 14 and files probed before audio titles were captured are detected by the
  missing `AudioTitles` list instead. Files already stamped 15 are unaffected.
- **User title import: `region` must be a two-letter ISO 3166-1 code** (HTTP 400
  otherwise). A longer value produced a tag such as `fr-canada` that could never match a
  Regional Translation Variants entry.

### Changed

- Custom Format Priority: removed the unused "regular score" calculation left over from
  an earlier design (no behaviour change).
- Docs: the regional-translations page now says plainly that Regional Translation
  Variants is **not** empty by default and what that drops from `OnePerRegion` searches.

Container image: `ghcr.io/krz-w/radarr:6.3.0.10514-krzw.3`.

## [v6.3.0.10514+krzw.2] — based on Radarr 6.3.0.10514

### Changed

- **User title import pipeline moved into Core** (`Movies/UserTitles/`). The two import
  endpoints are now thin controllers over `IUserTitleImportService`; movie resolution, the
  cross-movie guard, language mapping and the summary were previously duplicated across
  the two controllers in the API project. Behaviour is unchanged for existing callers.
  Improvements that came with the move: the guard runs **one** title sweep per movie
  instead of three queries per title (per-title attribution only when a collision is
  found); a row that throws is reported in a new `moviesFailed` list and the request
  continues instead of returning HTTP 500 with partial writes; requests are validated up
  front (max 5000 movies, 100 titles per movie, 500 characters per title → HTTP 400);
  the summary gains `titlesGuarded`, `titlesUnknownLanguage` and `titlesAlreadyPresent`
  (their sum is the existing `titlesSkipped`); `titles` is accepted as an alias of
  `missingFrenchTitles`. `RegionalLanguageTag` is now the single definition of the
  `RegionalLanguage` storage shape, used by both SkyHook (TMDB rows) and the importer.
  See [docs](docs/features/user-alternative-titles.md#architecture).

Container image: `ghcr.io/krz-w/radarr:6.3.0.10514-krzw.2`.

## [v6.3.0.10514+krzw.1] — based on Radarr 6.3.0.10514

### Changed

- **Rebased onto Radarr 6.3.0.10514** (from 6.2.1.10461; 7 upstream commits, no
  conflicts in fork code). Picks up upstream's *custom formats with year for imported
  files* fix, the Simkl import-list fix and the StyleCop bump. All fork features
  unchanged; fork commit hashes cited in `docs/features/*.md` were refreshed.
- **Fork markers:** every fork change to an upstream source file now carries a
  `krzw(<feature>)` comment (116 markers across 44 files; previously 3). Comment-only
  change, no functional difference. `git grep -n 'krzw('` lists them.
- **CI:** `docker-image.yml` now also builds `feat/**` branches; `docker-release.yml`
  only triggers on `v*krzw*` tags so a mirrored upstream tag can never publish a
  release image.
- **Repository hygiene:** default branch is `personal/all-features-master`; the
  40 upstream development branches that had been mirrored into the fork were removed
  (they still exist on Radarr/Radarr); `origin/master` and `origin/develop` are now
  current upstream mirrors instead of 2025 snapshots; the byte-identical duplicate
  `feature/custom-format-priority-mode` was dropped in favour of the `-master` branch.

Container image: `ghcr.io/krz-w/radarr:6.3.0.10514-krzw.1`.

## [v6.2.1.10461+krzw.11] — based on Radarr 6.2.1.10461

### Fixed

- **Stuck "Import Pending" self-heal now actually reaches `ImportPending` items.**
  krzw.10 placed the revert inside `CompletedDownloadService.Check`, but the download
  monitor only calls `Check` for `Downloading`/`ImportBlocked` items; `ImportPending`
  items are routed to `Import` on every run instead, so only the `ImportBlocked` half
  of the fix was live. The same guard now sits at the top of `Import`: a client item
  no longer reported `Completed` reverts to `Downloading` with its stale warnings
  cleared, before any import is attempted.
- **Library rescans no longer reject existing files on language.** The import-time
  language check (`LanguageSpecification`) ran on files already inside the library
  during disk rescans and DB rebuilds, refusing to map any file whose audio language
  did not contain the profile language — including the atomic-upgrade crash-recovery
  path. Existing files now skip the check, matching the minimum-CF-score spec.

### Changed

- Frontend lint (prettier) clean on `MediaManagement.tsx`; no functional change.
- Docs: added the User Alternative Titles row to `docs/README.md`; corrected its
  `Since:` line; fixed the sample dataset (`"region": "CA"`, not `"QC"`); the
  setting is named **Translation Search Mode** as in the UI; user-guide table of
  contents lists all recipes; image-pin examples point at the current release;
  `docs/releasing.md` no longer references non-existent `upstream`/`myfork` remotes
  and its base-version check works on this clone.

Container image: `ghcr.io/krz-w/radarr:6.2.1.10461-krzw.11`.

## [v6.2.1.10461+krzw.10] — based on Radarr 6.2.1.10461

### Fixed

- **Downloads permanently stranded in "Import Pending" (mark-failed mid-download):** a
  transient completed-state misread from the download client (seen during external
  recheck/relocate operations) moved a still-downloading item to `ImportPending` /
  `ImportBlocked` with a stale import warning attached. Once there, the item never
  recovered — the completed-download check returns early for any item the client no
  longer reports as `Completed`, so the state and its warning persisted while the
  download was still running, and external queue cleaners read that warning as a failed
  import and marked the grab failed mid-download. Such items now self-heal on the next
  refresh: the state reverts to `Downloading` and the stale warnings are cleared until
  the client actually reports the download complete. Settled states (`Imported`,
  `Failed`, `Ignored`) are left untouched. Ported from the Sonarr fork, where the same
  defect was found; the code path is identical in both. See
  [docs](docs/features/completed-download-handling.md#stuck-import-pending-self-heal).

Container image: `ghcr.io/krz-w/radarr:6.2.1.10461-krzw.10`.

## [v6.2.1.10461+krzw.9] — based on Radarr 6.2.1.10461

### Fixed

- **Phantom empty slots on failed upgrade imports (data loss):** an upgrade import
  deleted the existing file and its DB row *before* moving the replacement into the
  library, so any failure after that point (destination error, crash, DB write failure)
  destroyed the old file while importing nothing — with no recycle bin configured, the
  loss was permanent. Seen in production as chronic *grabbed → movieFileDeleted/Upgrade
  → no import → missing → re-grab* loops that only manual repair broke. The ordering is
  inherited from upstream; the fork's priority-CF upgrades made it fire far more often.
  Upgrades are now **atomic**: the existing file is parked aside (renamed), the
  replacement is imported and committed, and only then is the original recycled — any
  failure restores the original and returns a moved replacement to the download folder.
  See [docs](docs/features/atomic-upgrade-imports.md).
- **Manual Import no longer 500s on stale file rows:** a database-referenced movie file
  missing from disk made the Manual Import listing throw a fatal
  `FileNotFoundException`; it now logs a warning and lists the item with its last-known
  size.

Container image: `ghcr.io/krz-w/radarr:6.2.1.10461-krzw.9`.

## [v6.2.1.10461+krzw.8] — based on Radarr 6.2.1.10461

### Fixed

- **Library rescans no longer reject existing files below the minimum CF score.**
  The fork's import-time `MinFormatScore` enforcement also ran on unmapped files
  already inside a movie folder during a disk rescan; a file scoring below the
  profile minimum was rejected on every rescan and never mapped into the database
  (present on disk, invisible to Radarr, movie still treated as missing).
  Existing files now skip the check, matching the convention of the other
  import-gatekeeping specs. Enforcement on the download/import path is unchanged.
  Mirrors the same fix in the Sonarr fork (`v4.0.19.2979+krzw.8`).

Container image: `ghcr.io/krz-w/radarr:6.2.1.10461-krzw.8`.

## [v6.2.1.10461+krzw.7] — based on Radarr 6.2.1.10461

### Fixed

- **Cross-movie guard in `UpsertUserTranslations`:** the translation service
  relied entirely on the controller calling `UserTitleImportGuard.IsSafeForMovie`
  to prevent cross-movie collisions. Added `FindByCleanTitles` to the translation
  repository and an inline guard matching what `UpsertUserTitles` already had, so
  the service rejects collisions regardless of caller.
- **Null body handling on both import endpoints:** a null or malformed JSON body
  on `POST /api/v3/alttitle/user/import` or `POST /api/v3/translation/user/import`
  caused an unhandled `NullReferenceException` (500). Both now return an empty
  summary.
- **Missing `[Consumes("application/json")]`** on the alt-title import endpoint,
  matching the translation endpoint.

Container image: `ghcr.io/krz-w/radarr:6.2.1.10461-krzw.7`.

## [v6.2.1.10461+krzw.6] — based on Radarr 6.2.1.10461

### Fixed

- **User title imports no longer risk misidentifying releases.** The alt-titles
  importer's cross-movie guard only queried the AlternativeTitles table, so a
  curated title that already belonged to another movie's *translation* slipped
  through — and since `MovieService.FindByTitle` checks alternative titles before
  translations, that movie's releases would have resolved to the wrong movie. Both
  importers now share one guard covering movie titles, alternative titles, and
  translations. Titles rejected by it are counted as skipped instead of vanishing
  from the summary.
- **Language codes are canonicalised before building the translation tag.**
  `language: "fra"` resolved to French but stored `RegionalLanguage "fra-ca"` — a
  value no consumer recognises, so the Regional Translation Variants filter dropped
  it from search and `OnePerRegion` counted it as a separate region. The tag now
  uses the resolved two-letter code, and a region carried in the language field
  (`fr-CA`) is honoured when no explicit region is given.

### Docs

- The user-guide recipe now covers the translations importer alongside the
  alt-titles one, and spells out the region rule: `CA` for Quebec, **omit `region`
  for France** (`FR` stores `fr-fr`, which the variants filter drops).
- `FORK.md`'s feature row now mentions the searchable regional translations, its
  `Current fork version` line is current again, and `docs/releasing.md` gained a
  step so that line stops going stale each release.

Container image: `ghcr.io/krz-w/radarr:6.2.1.10461-krzw.6`.

## [v6.2.1.10461+krzw.5] — based on Radarr 6.2.1.10461

### Added

- **User regional translations (Phase 1b):** curated regional titles can now be
  imported as first-class `MovieTranslations` rows so the production search modes
  (`OnePerRegion` + Regional Translation Variants) emit them as queries with no
  search-code changes. Adds `MovieTranslations.SourceType` (migration 244); the
  translations refresh preserves non-TMDB rows with the same user-wins-over-TMDB
  duplicate rule as alt titles. New `POST /api/v3/translation/user/import` accepts
  the curated envelope with standard identifiers per title —
  `{title, language?, region?}` (ISO 639-1 + ISO 3166-1; language defaults to `fr`)
  — building lowercase `lang`/`lang-region` tags that match TMDB rows, so titles in
  any language are importable; idempotent against existing translations, global
  cross-movie clean-title guard across all title tables. The alt-titles endpoint
  remains for parse/import matching. See
  [features/user-alternative-titles.md](docs/features/user-alternative-titles.md).

Container image: `ghcr.io/krz-w/radarr:6.2.1.10461-krzw.5`.

## [v6.2.1.10461+krzw.4] — based on Radarr 6.2.1.10461

### Added

- **User alternative titles:** alternative titles with `SourceType != Tmdb` now
  survive metadata refreshes — `UpdateTitles` only reconciles TMDB-sourced rows, and
  an incoming TMDB duplicate of a preserved title is skipped instead of converting
  it. New `POST /api/v3/alttitle/user/import` endpoint bulk-upserts titles as
  `SourceType=User` from the curated FR/QC dataset format
  (`[{tmdbId, imdbId, movieTitle, year, missingFrenchTitles:[{title, region}]}]`);
  idempotent, library movies only, returns an added/skipped/not-found summary. User
  titles participate in search, release parsing, and import identification like any
  other alternative title. See
  [features/user-alternative-titles.md](docs/features/user-alternative-titles.md).

Container image: `ghcr.io/krz-w/radarr:6.2.1.10461-krzw.4`.

## [v6.2.1.10461+krzw.3] — based on Radarr 6.2.1.10461

### Fixed

- **Priority CF upgrades respect Upgrades Allowed:** a profile with upgrades disabled
  no longer auto-replaces files when a release carries a higher priority CF score.
  (Import stays permissive, matching upstream: the flag is a grab-side gate.)
- **Housekeeping no longer crashes with a long cooldown schedule:** with more than 10
  `IndexerCooldownPeriods` entries, a persisted escalation level past the default
  backoff table made `FixFutureProviderStatusTimes` throw on every run; the level is
  now clamped like `CalculateBackOffPeriod`.
- **Deterministic FR vs QC titles in renaming/NFOs:** with multiple translation rows
  per language (`fr` + `fr-CA`), `FileNameBuilder` and Kodi/Emby metadata picked by DB
  row order. Translations are now ordered: configured **Regional Translation Variants**
  first (in list order), then the bare-language row, then remaining variants
  alphabetically — a profile configured for `fr-CA` consistently gets the Quebec title.

Container image: `ghcr.io/krz-w/radarr:6.2.1.10461-krzw.3`.

## [v6.2.1.10461+krzw.2] — based on Radarr 6.2.1.10461

### Fixed

- **Regional translations:** the **Regional Translation Variants** list now actually
  restricts which region-qualified titles are searched in `OnePerRegion`/`AllTitles`
  modes — it was previously accepted but never read. Bare-language titles always pass,
  an empty list means no restriction, and `Standard` mode is unaffected.
  See [docs](docs/features/regional-language-and-translations.md).
- **CI:** a manual `docker-release.yml` dispatch now checks out the requested tag —
  previously it built the default branch HEAD but published it under the release tag,
  silently mislabeling an immutable release image. The image's `revision` label now
  records the actually-built commit.

### Docs

- The VFQ audio-title guide now prescribes a **separate** `VFQ (Audio)` custom format
  with a negated title condition — combining Audio Title and Release Title conditions
  in one format matches nothing at grab time (conditions AND by type group).
- Refreshed post-rebase `Source` hashes, fixed stale tag/image version examples, and
  added a mandatory image boot-test step to the release procedure.

Container image: `ghcr.io/krz-w/radarr:6.2.1.10461-krzw.2`.

## [v6.2.1.10461+krzw.1] — based on Radarr 6.2.1.10461

Maintenance release — rebased the fork onto upstream Radarr **6.2.1.10461** (from `6.1.1.10317`).
All fork features carry forward unchanged; the only fork-side change was dropping the incidental `global.json` .NET SDK pin in favor of upstream's. The full feature set is unchanged
from the previous release (below).

### Changed

- Rebased onto upstream Radarr **6.2.1.10461** (from 6.1.1.10317), picking up upstream's fixes
  between those versions. No fork feature behavior changed.

Container image: `ghcr.io/krz-w/radarr:6.2.1.10461-krzw.1`.

## [v6.1.1.10317+krzw.1] — based on Radarr 6.1.1.10317

First documented fork release. Bundles every feature currently merged into
`personal/all-features-master`. Container image:
`ghcr.io/krz-w/radarr:6.1.1.10317-krzw.1`.

### Added

- **Custom Format Priority Mode** — a per-custom-format **Priority** checkbox in the
  quality-profile editor. Priority CFs are compared *before* quality, so a language
  CF (e.g. VFQ) can win over a higher-quality release while still allowing quality
  upgrades within the same priority tier. Honored at grab, upgrade, and import.
  See [docs](docs/features/custom-format-priority-mode.md).
- **"Audio Title" custom format condition** — a new regex condition that matches
  against each audio stream's title tag. Audio-track titles are now captured into
  `MediaInfoModel.AudioTitles`, enabling content-based VFQ detection for releases
  scene-named only "FRENCH". See [docs](docs/features/vfq-audio-title-detection.md).
- **Regional translation settings** — `RegionalTranslationVariants` plus a
  `RegionalTranslationSearchMode` (Standard / OnePerRegion / AllTitles) in
  *Settings → Media Management*. `AllTitles` also folds in TMDB alternative titles.
  Adds DB migration 243 and a `RegionalLanguage` column on movie translations.
  See [docs](docs/features/regional-language-and-translations.md).
- **Configurable indexer cooldown** — `IndexerCooldownPeriods` (CSV of minutes) in
  *Settings → Indexers → Options (advanced)*, replacing the hard-coded escalation
  schedule for indexers only. See [docs](docs/features/configurable-indexer-cooldown.md).
- **Docker image + GHCR publishing** — multi-stage `Dockerfile` (.NET 8),
  LinuxServer.io-compatible entrypoint (PUID/PGID/TZ/UMASK, `/config` volume, port
  7878), and a GitHub Actions workflow that pushes to `ghcr.io/krz-w/radarr`.
  See [docs](docs/features/docker-deployment.md).

### Changed

- Initial **grab/release selection** now ranks the priority-CF tier ahead of quality
  (`DownloadDecisionComparer`), matching the upgrade path. Backward compatible: with
  no CF flagged Priority, scores are 0 and ordering is unchanged.
- **Import-side upgrade decisions** mirror the grab-side priority-first logic, so a
  file grabbed for a priority language is no longer refused at import by a
  quality-only check.
- **Priority-upgrade rejection messages** now list the matched custom formats and
  absolute scores for both the new and existing file (previously only a delta).
- **MediaInfo schema** bumped 14 → 15 (CURRENT and MINIMUM) so existing files
  re-probe and gain `AudioTitles` on the next library scan.

### Fixed

- **MinFormatScore is now enforced at import time** (mirrors the grab-side
  `CustomFormatAllowedByProfileSpecification`). Adds the `CustomFormatMinimumScore`
  rejection reason.
- **Quality-profile Language is now enforced at import time** (mirrors the grab-side
  `LanguageSpecification`), re-checking the MediaInfo-derived languages. Fixes
  wrong-language files importing over correctly-tagged ones (reproducible with some
  QxR releases). Adds the `WantedLanguage` rejection reason.
- **`IsoLanguages.Find()` fallback** for regional codes with no exact entry
  (e.g. `fr-BE`, `de-AT`, `zh-TW`) now returns the base language instead of `null`.
- **`RegionalLanguage` was always `null`** because SkyHook never populates
  `Iso31661`; now uses SkyHook's full language code (e.g. `fr-ca`) directly.
- **ffprobe is bundled** in the Docker image (ffmpeg apt package + symlink to
  `/app/ffprobe`); imports no longer fail at sample-detection with
  "Cannot determinate if file is a sample". `mediainfo` dropped, `jq` added.
- **`groupadd`/`useradd` use `-o`** so PUID/PGID can reuse an existing GID/UID;
  fixes container start failure when `PGID=100` (a common Proxmox/LXC default)
  collides with Debian's `users` group.

[Unreleased]: https://github.com/KrZ-W/Radarr/compare/v7.1.2.11103+krzw.3...HEAD
[v7.1.2.11103+krzw.3]: https://github.com/KrZ-W/Radarr/releases/tag/v7.1.2.11103%2Bkrzw.3
[v7.1.2.11103+krzw.2]: https://github.com/KrZ-W/Radarr/releases/tag/v7.1.2.11103%2Bkrzw.2
[v7.1.2.11103+krzw.1]: https://github.com/KrZ-W/Radarr/releases/tag/v7.1.2.11103%2Bkrzw.1
[v6.4.4.10685+krzw.7]: https://github.com/KrZ-W/Radarr/releases/tag/v6.4.4.10685%2Bkrzw.7
[v6.4.4.10685+krzw.6]: https://github.com/KrZ-W/Radarr/releases/tag/v6.4.4.10685%2Bkrzw.6
[v6.4.4.10685+krzw.5]: https://github.com/KrZ-W/Radarr/releases/tag/v6.4.4.10685%2Bkrzw.5
[v6.4.4.10685+krzw.4]: https://github.com/KrZ-W/Radarr/releases/tag/v6.4.4.10685%2Bkrzw.4
[v6.4.4.10685+krzw.3]: https://github.com/KrZ-W/Radarr/releases/tag/v6.4.4.10685%2Bkrzw.3
[v6.4.4.10685+krzw.2]: https://github.com/KrZ-W/Radarr/releases/tag/v6.4.4.10685%2Bkrzw.2
[v6.4.4.10685+krzw.1]: https://github.com/KrZ-W/Radarr/releases/tag/v6.4.4.10685%2Bkrzw.1
[v6.3.0.10514+krzw.14]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.14
[v6.3.0.10514+krzw.13]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.13
[v6.3.0.10514+krzw.12]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.12
[v6.3.0.10514+krzw.11]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.11
[v6.3.0.10514+krzw.10]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.10
[v6.3.0.10514+krzw.9]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.9
[v6.3.0.10514+krzw.8]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.8
[v6.3.0.10514+krzw.7]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.7
[v6.3.0.10514+krzw.6]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.6
[v6.3.0.10514+krzw.5]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.5
[v6.3.0.10514+krzw.4]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.4
[v6.3.0.10514+krzw.3]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.3
[v6.3.0.10514+krzw.2]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.2
[v6.3.0.10514+krzw.1]: https://github.com/KrZ-W/Radarr/releases/tag/v6.3.0.10514%2Bkrzw.1
[v6.2.1.10461+krzw.11]: https://github.com/KrZ-W/Radarr/releases/tag/v6.2.1.10461%2Bkrzw.11
[v6.2.1.10461+krzw.10]: https://github.com/KrZ-W/Radarr/releases/tag/v6.2.1.10461%2Bkrzw.10
[v6.2.1.10461+krzw.9]: https://github.com/KrZ-W/Radarr/releases/tag/v6.2.1.10461%2Bkrzw.9
[v6.2.1.10461+krzw.8]: https://github.com/KrZ-W/Radarr/releases/tag/v6.2.1.10461%2Bkrzw.8
[v6.2.1.10461+krzw.7]: https://github.com/KrZ-W/Radarr/releases/tag/v6.2.1.10461%2Bkrzw.7
[v6.2.1.10461+krzw.6]: https://github.com/KrZ-W/Radarr/releases/tag/v6.2.1.10461%2Bkrzw.6
[v6.2.1.10461+krzw.5]: https://github.com/KrZ-W/Radarr/releases/tag/v6.2.1.10461%2Bkrzw.5
[v6.2.1.10461+krzw.4]: https://github.com/KrZ-W/Radarr/releases/tag/v6.2.1.10461%2Bkrzw.4
[v6.2.1.10461+krzw.3]: https://github.com/KrZ-W/Radarr/releases/tag/v6.2.1.10461%2Bkrzw.3
[v6.2.1.10461+krzw.2]: https://github.com/KrZ-W/Radarr/releases/tag/v6.2.1.10461%2Bkrzw.2
[v6.2.1.10461+krzw.1]: https://github.com/KrZ-W/Radarr/releases/tag/v6.2.1.10461%2Bkrzw.1
[v6.1.1.10317+krzw.1]: https://github.com/KrZ-W/Radarr/releases/tag/v6.1.1.10317%2Bkrzw.1
