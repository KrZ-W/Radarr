# Audio Language Verification

> **Status:** stable · **Since:** `v6.3.0.10514+krzw.6` · **Surface:** Settings → Media Management → *Audio Language Verification* (advanced), `MovieFile.AudioLanguageVerification` (`GET /api/v3/moviefile`)

## What it does

When a download's audio-track language **tags** are not trustworthy, Radarr listens to a
short clip of each suspicious track with a self-hosted **Whisper** speech-recognition
server and uses the detected language instead of the tag. A file whose release name says
`FRENCH` but whose only track is tagged `eng` — and really is French — imports with
`Languages = French`, keeps its VFQ/French custom formats, and is not offered a "French"
upgrade it does not need. A file that has no French audio at all is still rejected, and the
rejection reason now says the audio was **verified**, not merely tagged.

The per-track outcome (stream index, tag, detected language, confidence, source, time) is
stored on the movie file as `AudioLanguageVerification`; the [Audio Track Retag](audio-track-retag.md)
feature consumes it to rewrite the tags after import. **This feature itself never modifies files.**

This replaces the detection half of the external `frtag_rescue.py` script (queue scan →
ffprobe → Whisper per track layout). The retag half is [Audio Track Retag](audio-track-retag.md).

## Why it exists

French/Quebec releases are routinely muxed with the audio track tagged `eng` or `und`
(the mux tool's default), and some groups label the *subtitle* language as the audio
language in the release name. [Import-time Enforcement](import-time-enforcement.md) then
does its job and rejects the file as "not French" — correctly, on the evidence it has —
and the release lands in the blocklist. Rescuing those downloads meant running a script
that probed the audio with Whisper, retagged a staging copy and re-imported. Doing the
detection inside the import pipeline removes the script and, more importantly, makes the
decision *before* the file is rejected.

## Dependency: whisper-asr-webservice

The detector is [`onerahmet/openai-whisper-asr-webservice`](https://github.com/ahmetoner/whisper-asr-webservice),
the same container Bazarr's Whisper provider uses. Radarr calls only
`POST {endpoint}/detect-language` with a WAV clip and reads
`{"language_code": "fr", "confidence": 0.97}`. Any model size works; `small` or `base` is
plenty for language identification. The server must be reachable from the Radarr
container; it is **not** bundled.

```yaml
whisper:
  image: onerahmet/openai-whisper-asr-webservice:latest
  environment:
    - ASR_MODEL=base
    - ASR_ENGINE=faster_whisper
  ports:
    - "9000:9000"
```

`ffmpeg` is required next to `ffprobe` for the clip extraction. The fork's image installs
it and symlinks both into `/app/bin`; on other installs `ffmpeg` on `PATH` is enough.

## Configuration

Settings → Media Management → **Audio Language Verification** (show advanced):

| Setting | Default | Meaning |
|---|---|---|
| **Enable** | off | Master switch. Off, or an empty endpoint, means no probe is ever made. |
| **Whisper Endpoint** | empty | Base URL of the whisper-asr-webservice, e.g. `http://whisper:9000`. Validated as a URL when enabled. |
| **Confidence Threshold** | `0.85` | A detection at or above this overrides the tag; below it the tags are kept (but the outcome is still recorded). |
| **Clip Offset** | `300` s | Where the sample starts. |
| **Clip Length** | `30` s | Sample length. Files shorter than offset + length are sampled from the middle. |
| **Verify Tagged Tracks** | Never | Also probe tracks already tagged with an expected language: *Never*, *For release groups* (list below), *Always*. |
| **Verify Tagged Tracks For Groups** | empty | Comma-separated release groups for the *For release groups* mode (case-insensitive). |
| **Timeout** | `120` s | Total time budget per probed track: the clip extraction gets at most a third of it, the detector call whatever is left. |

All fields are on `GET/PUT /api/v3/config/mediamanagement`
(`audioLanguageVerification*`). "Expected languages" are never hard-coded: they come from
the movie's quality profile — its **Language** (with *Original* resolved through the
movie) plus the languages asked for by positively scored **Language** conditions in the
profile's custom formats. French is the dataset this was built for, not a constant.

## Behavior

### When a probe runs (trigger policy)

`MediaFiles/AudioLanguage/AudioLanguageTriggerPolicy` is a pure class evaluated once per
file inside the language aggregation, after MediaInfo has been read. Inputs:

- **claim** — union of the languages parsed from the file name, the folder, the download
  client item title and the *grab* history row of this download (that is where indexer
  language flags travel);
- **evidence** — the language tag of every audio stream (from the ffprobe JSON MediaInfo
  already holds; nothing is re-probed);
- **expectation** — profile Language, plus whether any custom format used by the profile
  has a Language condition and which languages the positive ones want.

Nothing is probed when the feature is off, the endpoint is empty, the file is already in
the library (rescan / existing file), MediaInfo is missing, **or the profile Language is
*Any* and no custom format in the profile has a Language condition** (fast path). Otherwise
the first rule that applies decides which tracks are sent:

> **Fixed after `v6.4.4.10685+krzw.5` (latent, Sonarr bug F11b ported).** The augmenter read
> the profile from `Movie.QualityProfile`. `MovieRepository.All()` attaches hydrated profiles,
> but every other query (`Get`, `FindByTitles`, the paged ones) joins the row through Dapper
> and bypasses `QualityProfileRepository.Query`, the only place that replaces the Id-only
> `CustomFormat` stubs with the real formats. On that path no format item had `Specifications`,
> so "no language condition" was always true and `CustomFormatLanguages` was empty. Radarr kept
> probing only because the profile *Language* column satisfies the fast path on its own; a
> profile set to *Any* that relied on a language format alone would never have probed. The
> profile is now resolved through `IQualityProfileService.Get(movie.QualityProfileId)`.

| # | Trigger | Probed tracks |
|---|---|---|
| a | **Contradiction** — the claim contains a language no track is tagged with | every track (none carries the claimed language) |
| b | **Unknown** — a track is tagged `und` or has no language tag | those tracks |
| c | **Impending rejection** — with the tags as they are, the import-time Language check would reject the file, or (when the profile uses a language CF) its custom-format score would fall below *MinFormatScore* | every track not tagged with an expected language |
| d | **Positive verification** — a track is tagged with an expected language | those tracks; only per the *Verify Tagged Tracks* setting |

### The probe

`WhisperAsrAudioLanguageProbe` extracts one audio stream (`ffmpeg -ss <offset> -t <length>
-map 0:a:N -ac 1 -ar 16000 pcm_s16le`, argument list, no shell) to a temp WAV, POSTs it as
`audio_file` to `/detect-language`, deletes the temp file and maps the ISO 639-1 code back to
a Radarr language. The *Timeout* setting is one budget per track: ffmpeg gets at most a
third of it (`120` s → 40 s) and the detector call gets what is left when the clip exists;
a track can therefore never take longer than the setting. **It never throws into the
import**: ffmpeg failure, timeout, connection refused, HTTP error, an unparsable reply, or
any unexpected exception inside the augmenter (history lookup included) logs one warning
and returns "no result", and the import proceeds on the existing evidence exactly as before
the feature.

### Cache: one probe per track layout per pack

Results are cached in memory per *(pack, track layout, stream)*, where the pack is the
download client item id (or the parent folder for a manual/folder import) and the layout is
the ordered list of `(codec, channels, language tag, title)` of the audio streams. All files
of a pack that share a layout reuse the first file's answer, so a 10-file download with one
layout costs one probe per triggered track, not ten. Failed probes are cached too, but only
for **15 minutes** (a down server costs one attempt per layout per quarter hour, and a
retry once Whisper is back probes again); successful results expire after 12 hours.

### Result

- If at least one probed track is detected **at or above the threshold**, the augmenter
  returns the per-track languages (detected for verified tracks, tag for the others) with
  confidence `AudioProbe`, which ranks **above MediaInfo**. The file's `Languages`, custom
  formats and import-time checks then see the verified languages.
- Below the threshold, or when every probe failed, the augmenter returns nothing and the
  languages come from MediaInfo as today.
- Either way the per-track outcome is stored on the `LocalMovie` and copied to
  `MovieFile.AudioLanguageVerification` when the file is imported (migration 245 adds the
  column). It is written **at import only**: `RescanMovie`, `UpdateMediaInfo` and the
  existing-file path of a disk scan neither re-probe nor rewrite it.

### Rejection reason

When triggers a–c fired, the probe ran, and the file is still rejected by the import-time
Language check (or the MinFormatScore check while a language CF is in play), the rejection
message ends with e.g.:

```
File audio language English does not contain the profile's required language (French). Audio verified: no French track (detected en 0.97, en 0.94)
```

What is rejected does not change — only the text, so the blocklist and history say the
audio was actually checked.

### Manual import

Manual import runs the same aggregation, so a file listed in *Manual Import* is probed by
the same rules and the record follows the file into the library. The languages you pick in
the manual-import dialog still win over the detected ones (as they win over MediaInfo).

## Cost

Per triggered import: one ffmpeg extraction of *Clip Length* seconds per probed track
(sub-second on local disk) and one Whisper call per *(layout, track)* — typically 1–3 s
with `faster_whisper`/`base` on CPU, longer for large models. Nothing runs for files whose
tags already satisfy the profile unless *Verify Tagged Tracks* asks for it. Nothing runs
at grab time, at rescan, or for libraries whose profiles do not care about language.

## Not covered / follow-up

- **Audio Track Retag** is the separate feature that rewrites the track language tags from
  this record after import (`mkvpropedit`, header-only, with hardlink-aware modes); see
  [audio-track-retag.md](audio-track-retag.md). Since `v6.3.0.10514+krzw.8`.
- Grab-time decisions, custom-format calculation and the [Audio Title](vfq-audio-title-detection.md)
  condition are untouched.

## Related

- [Import-time Enforcement](import-time-enforcement.md) — the check whose rejection this
  feature prevents (or makes truthful).
- [VFQ Audio-Title Detection](vfq-audio-title-detection.md) — the other content-based
  language signal.
- User Guide: [Rescue mislabeled French audio](../user-guide.md#recipe-rescue-mislabeled-french-audio).

## Upstream

State as of 2026-09-10:

- [Radarr#11385](https://github.com/Radarr/Radarr/issues/11385) — *Support for External
  Audio Language Provider / AI-Assisted Tagging* (open, Needs Triage, filed 2026-03). Asks for
  exactly this: files whose tracks are tagged `und`/`eng` regardless of content, detected by
  an external provider such as Whisper and used for language scoring. **Fixed here** for the
  detection half; the tags are rewritten by [Audio Track Retag](audio-track-retag.md).
- [Sonarr#8453](https://github.com/Sonarr/Sonarr/issues/8453) — the same request on Sonarr
  (closed *not planned* the day it was filed, 2026-03; maintainers pointed to *Import Using
  Script* / a post-import custom script calling ffmpeg+whisper). The Sonarr fork implements it
  natively, see the Sonarr copy of this page.
- [Sonarr#7523](https://github.com/Sonarr/Sonarr/issues/7523) — *Reject Import if Audio
  Language is Wrong* (closed not planned, 2024-12; deferred to #5598). Adjacent: the fork's
  [Import-time Enforcement](import-time-enforcement.md) does the rejection and this feature
  makes sure it is based on verified audio, not tags.
- [Sonarr#5598](https://github.com/Sonarr/Sonarr/issues/5598) — *Improve CF Comparison
  Between Release and File* (open). Related discussion.

This fork does not submit changes upstream.

## Source

Branch `feature/audio-language-verification-master` (cut from `v6.3.0.10514`), merged into
`personal/all-features-master`. Key files:
`MediaFiles/AudioLanguage/*` (`AudioLanguageTriggerPolicy`, `WhisperAsrAudioLanguageProbe`,
`FfmpegAudioClipExtractor`, `AudioLanguageProbeCache`, `FfprobeAudioTrackLayoutReader`,
`AudioLanguageVerification`, `AudioLanguageVerificationMessage`),
`MediaFiles/MovieImport/Aggregation/Aggregators/Augmenters/Language/AugmentLanguageFromAudioProbe.cs`,
`Datastore/Migration/245_add_audio_language_verification_to_movie_files.cs`,
`Configuration/ConfigService.cs`, `Radarr.Api.V3/Config/MediaManagementConfig*`,
`frontend/src/Settings/MediaManagement/MediaManagement.tsx`. The rejection-text hunks live
in the import-enforcement specs (`MovieImport/Specifications/LanguageSpecification.cs`,
`MinimumCustomFormatScoreSpecification.cs`) on the aggregate and their own fix branches.
`git grep -n 'krzw(audio-language-verification)'` lists every touch of an upstream file.
