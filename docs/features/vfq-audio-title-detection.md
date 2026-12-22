# VFQ Audio-Title Detection ("Audio Title" custom format condition)

> **Status:** stable · **Since:** `v6.1.1.10317+krzw.1` · **Surface:** Settings → Custom Formats

## What it does

Adds a new **"Audio Title"** custom format condition (a regex condition, like the
existing "Release Title" / "Edition" conditions) that matches against the **title tag
of each audio stream** in a file.

The titles come from upstream's media info: since Radarr 7 every audio stream is stored with
its title (`MediaInfoModel.AudioStreams[].Title`), and the condition reads those on both the
import path (`LocalMovie`) and the file-rescan path (`MovieFile`). Fork builds on Radarr 6
captured the titles themselves into `MediaInfoModel.AudioTitles`; that list is only read now,
as a fallback for files that have not been re-probed since the upgrade.

The result: you can detect **VFQ (Quebec French)** from the *content* of a file, even
when the release was scene-named only `FRENCH` with no VFQ token in the title.

## Why it exists

VFQ releases are frequently named only "FRENCH" with no `VFQ`/`VOQ` marker, so a
title-regex VFQ custom format never fires and the file is scored as generic French.
It then loses upgrade comparisons to non-VFQ French releases — and, because the
incumbent's score can be higher, can be **blocked from importing entirely**.

Radarr previously captured **no per-audio-track metadata** and had **no** condition
able to read it, so VFQ simply couldn't be detected from file content. This condition
closes that gap: distributors and encoders very often label the audio track itself
(e.g. `VFQ`, `Français (Québec)`, `French CA`), which survives even a generic
release name.

## Configuration

> **Important — use a separate custom format.** Do **not** add the Audio Title
> condition to your existing title-based VFQ format. Conditions are grouped by type
> and the groups are **ANDed**, and audio titles only exist for *files* (import /
> rescan) — remote releases being evaluated for grab never have them. A format that
> combines Release Title and Audio Title conditions therefore matches **nothing at
> grab time**, silently disabling your VFQ preference.

1. **Settings → Custom Formats → Add** — create a new format, e.g. **`VFQ (Audio)`**,
   alongside (not inside) your title-based VFQ format.
2. Add an **Audio Title** condition (Required) with a regex matching the audio-track
   labels you see in your VFQ files, e.g.:

   ```
   \bVFQ\b|\bVOQ\b|Qu[eé]b|Canad
   ```

3. Add a **negated, Required "Release Title"** condition containing your title-VFQ
   regex ("title not already VFQ"). This makes the two formats mutually exclusive, so
   a file scores VFQ exactly once — via the title format *or* the audio format, never
   both. If you have other exclusions on the title format (e.g. "Not VF2"), mirror
   them here too.
4. Save.
5. In your quality profile, give `VFQ (Audio)` the **same score and the same Priority
   flag** as the title VFQ format (see
   [Custom Format Priority Mode](custom-format-priority-mode.md)). Equal scores matter:
   a candidate release can only ever match the *title* format at grab, so if the audio
   format scored higher, a file detected via audio could never be quality-upgraded
   (every candidate would look like a priority downgrade).

> **Tip — find the actual labels:** in Radarr, open a movie file's **Media Info**, or
> run `ffprobe yourfile.mkv` and look at each audio stream's `title`. Build your regex
> from what's really there.

## Behavior & edge cases

- **Existing library after the move to Radarr 7.** Migration 250 converts stored media info to
  per-stream arrays without titles, and upstream raised the minimum media info revision to 16,
  so every file is re-probed on its **next library scan / refresh** and gains stream titles.
  Until that scan runs the condition matches on the `audioTitles` list an earlier fork build
  stored (the migration leaves that key in place), so no file loses the format in between.
- **Empty titles match nothing.** Files whose audio streams have no title tag simply
  don't satisfy the condition (it returns false rather than erroring).
- **Grab time is title-only.** Audio Title conditions can never match a remote
  release (there is no file to probe yet), so this feature cannot *cause* a grab —
  it corrects the score **after import**, protecting a content-detected VFQ file from
  being replaced. That is also why the condition must live in its own format (see
  Configuration above), never combined with Release Title conditions.
- **Quality upgrades still flow.** With the mutual-exclusion setup above, a file
  detected via audio scores the same priority as a title-tagged VFQ release, so a
  better-quality title-VFQ candidate compares as an equal-priority quality upgrade
  rather than a priority downgrade.

## Related

- [Custom Format Priority Mode](custom-format-priority-mode.md) — the partner feature;
  flag the VFQ format **Priority** so content-detected VFQ wins.
- [Import-time Enforcement](import-time-enforcement.md) — keeps a wrong-language file
  from importing over a correct one once VFQ is scored properly.
- User Guide: [Detect VFQ from audio tracks](../user-guide.md#recipe-detect-vfq-from-audio-tracks).

## Upstream

No upstream request asks for an audio-stream-title condition. The nearest is
[Radarr#10160](https://github.com/Radarr/Radarr/issues/10160) — skip file parsing for custom
formats (closed Won't Fix 2024), i.e. the opposite direction. The Sonarr fork's copy of this
feature belongs to Sonarr's open
[#5598 Improve CF Comparison Between Release and File](https://github.com/Sonarr/Sonarr/issues/5598)
discussion.

## Source

Commit: `f542329fd`. Key files:
`CustomFormats/Specifications/AudioTitleSpecification.cs` (`ImplementationName = "Audio Title"`),
`CustomFormats/CustomFormatInput.cs`, `CustomFormats/CustomFormatCalculationService.cs`,
`MediaFiles/MediaInfo/MediaInfoModel.cs`, `MediaFiles/MediaInfo/VideoFileInfoReader.cs`.
