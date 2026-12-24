using NLog;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    // krzw(indexer-missing-only): an indexer flagged "Missing Items Only" is never used to replace an existing file
    public class IndexerMissingItemsOnlySpecification : IDownloadDecisionEngineSpecification
    {
        private readonly ICachedIndexerSettingsProvider _indexerSettingsProvider;
        private readonly Logger _logger;

        public IndexerMissingItemsOnlySpecification(ICachedIndexerSettingsProvider indexerSettingsProvider, Logger logger)
        {
            _indexerSettingsProvider = indexerSettingsProvider;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteMovie subject, ReleaseDecisionInformation information)
        {
            if (subject.Release == null || subject.Movie == null || !subject.Movie.HasFile)
            {
                return DownloadSpecDecision.Accept();
            }

            var settings = _indexerSettingsProvider.GetSettings(subject.Release.IndexerId);

            if (settings == null || !settings.MissingItemsOnly)
            {
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("Indexer {0} is limited to missing items and {1} already has a file, rejecting.", subject.Release.Indexer, subject.Movie);

            return DownloadSpecDecision.Reject(DownloadRejectionReason.IndexerMissingItemsOnly, "Indexer {0} is limited to missing items and the movie already has a file", subject.Release.Indexer);
        }
    }
}
