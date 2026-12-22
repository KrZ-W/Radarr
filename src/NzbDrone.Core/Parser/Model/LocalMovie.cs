using System;
using System.Collections.Generic;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.AudioLanguage;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MovieImport;  // krzw(edition-runtime-catalog)
using NzbDrone.Core.Movies;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Parser.Model
{
    public class LocalMovie
    {
        public string Path { get; set; }
        public long Size { get; set; }
        public ParsedMovieInfo FileMovieInfo { get; set; }
        public ParsedMovieInfo DownloadClientMovieInfo { get; set; }
        public DownloadClientItem DownloadItem { get; set; }
        public ParsedMovieInfo FolderMovieInfo { get; set; }
        public Movie Movie { get; set; }
        public List<DeletedMovieFile> OldFiles { get; set; }
        public QualityModel Quality { get; set; }
        public List<Language> Languages { get; set; }
        public IndexerFlags IndexerFlags { get; set; }
        public MediaInfoModel MediaInfo { get; set; }
        public bool ExistingFile { get; set; }
        public bool SceneSource { get; set; }
        public string ReleaseGroup { get; set; }
        public string Edition { get; set; }
        public string SceneName { get; set; }
        public bool OtherVideoFiles { get; set; }
        public List<CustomFormat> CustomFormats { get; set; } = [];
        public int CustomFormatScore { get; set; }
        public List<CustomFormat> OriginalFileNameCustomFormats { get; set; } = [];
        public int OriginalFileNameCustomFormatScore { get; set; }
        public GrabbedReleaseInfo Release { get; set; }
        public bool ScriptImported { get; set; }
        public string FileNameBeforeRename { get; set; }
        public string FileNameUsedForCustomFormatCalculation { get; set; }
        public bool ShouldImportExtras { get; set; }
        public List<string> PossibleExtraFiles { get; set; }
        public SubtitleTitleInfo SubtitleInfo { get; set; }

        // krzw(audio-language-verification): per-track probe outcome and why it ran; carried to MovieFile at import
        public List<AudioLanguageVerification> AudioLanguageVerification { get; set; }
        public AudioLanguageTrigger AudioLanguageTrigger { get; set; }

        // krzw(audio-track-retag): how the file actually reached the library (hardlink hint for the retag)
        public TransferMode? TransferMode { get; set; }

        // krzw(multi-edition): true when the user picked this movie row in manual import (reprocess, import, or a
        // listing opened for one row); the edition gate then trusts the row instead of comparing it with the
        // parsed edition. Rows resolved by title, tag or grab history leave it false.
        public bool EditionOverride { get; set; }

        // krzw(edition-runtime-catalog): true when ImportDecisionMaker moved this untagged file from the default row to the
        // sibling edition row its runtime matches; the edition gate and the runtime check then trust the row
        public bool EditionRuntimeRehomed { get; set; }

        // krzw(edition-runtime-catalog): the runtime evaluation of this file for one row, shared by the re-home and the import spec
        public EditionRuntimeEvaluation EditionRuntimeEvaluation { get; set; }

        // krzw(grabbed-release-title): sanitised title of the release this file was grabbed as.
        // CustomFormats above is the scoring ladder's result - the formats CustomFormatScore is computed
        // from - so the list and the score reported to notifications, scripts and history always agree.
        public string GrabbedReleaseTitle { get; set; }

        // krzw(grabbed-release-title): naming is the single deliberate carve-out. FileNameBuilder renders
        // the {Custom Formats} token from this legacy-ladder list, so switching the setting on never makes
        // Rename Files propose a library-wide rename. Left unset it falls back to CustomFormats, which is
        // exactly what naming read before this feature, so a LocalMovie built outside ImportDecisionMaker
        // or ManualImportService keeps its old behaviour and never renders a null.
        private List<CustomFormat> _namingCustomFormats;

        public List<CustomFormat> NamingCustomFormats
        {
            get => _namingCustomFormats ?? CustomFormats;
            set => _namingCustomFormats = value;
        }

        public override string ToString()
        {
            return Path;
        }

        public string GetSceneOrFileName()
        {
            if (SceneName.IsNotNullOrWhiteSpace())
            {
                return SceneName;
            }

            if (Path.IsNotNullOrWhiteSpace())
            {
                return System.IO.Path.GetFileNameWithoutExtension(Path);
            }

            return string.Empty;
        }

        public MovieFile ToMovieFile()
        {
            var movieFile = new MovieFile
            {
                DateAdded = DateTime.UtcNow,
                MovieId = Movie.Id,
                Path = Path.CleanFilePath(),
                Quality = Quality,
                MediaInfo = MediaInfo,
                Movie = Movie,
                ReleaseGroup = ReleaseGroup,
                Edition = Edition,
                Languages = Languages,
                IndexerFlags = IndexerFlags,
                SceneName = SceneName,
                OriginalFilePath = GetOriginalFilePath()
            };

            if (Movie.Path.IsParentPath(movieFile.Path))
            {
                movieFile.RelativePath = Movie.Path.GetRelativePath(Path.CleanFilePath());
            }

            return movieFile;
        }

        private string GetOriginalFilePath()
        {
            if (FolderMovieInfo != null)
            {
                var folderPath = Path.GetAncestorPath(FolderMovieInfo.OriginalTitle);

                if (folderPath != null)
                {
                    return folderPath.GetParentPath().GetRelativePath(Path);
                }
            }

            var parentPath = Path.GetParentPath();
            var grandparentPath = parentPath.GetParentPath();

            if (grandparentPath != null)
            {
                return grandparentPath.GetRelativePath(Path);
            }

            return System.IO.Path.GetFileName(Path);
        }
    }
}
