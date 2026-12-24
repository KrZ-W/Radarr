using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    // krzw(indexer-missing-only)
    [TestFixture]
    public class IndexerMissingItemsOnlySpecificationFixture : CoreTest<IndexerMissingItemsOnlySpecification>
    {
        private RemoteMovie _remoteMovie;

        [SetUp]
        public void Setup()
        {
            _remoteMovie = new RemoteMovie
            {
                Movie = new Movie { Id = 1, MovieFileId = 0 },
                Release = new ReleaseInfo { IndexerId = 7, Indexer = "Limited", Title = "Movie.2020.1080p-GRP" }
            };
        }

        private void GivenIndexer(bool missingItemsOnly)
        {
            Mocker.GetMock<ICachedIndexerSettingsProvider>()
                  .Setup(s => s.GetSettings(7))
                  .Returns(new CachedIndexerSettings { MissingItemsOnly = missingItemsOnly });
        }

        private void GivenMovieFile()
        {
            _remoteMovie.Movie.MovieFileId = 10;
        }

        [Test]
        public void should_accept_when_the_movie_has_no_file()
        {
            GivenIndexer(true);

            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_the_movie_has_a_file_and_the_indexer_is_limited()
        {
            GivenIndexer(true);
            GivenMovieFile();

            var decision = Subject.IsSatisfiedBy(_remoteMovie, new());

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.IndexerMissingItemsOnly);
        }

        [Test]
        public void should_accept_an_upgrade_when_the_indexer_is_not_limited()
        {
            GivenIndexer(false);
            GivenMovieFile();

            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_the_indexer_is_unknown()
        {
            GivenMovieFile();
            _remoteMovie.Release.IndexerId = 0;

            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_look_up_the_indexer_when_the_movie_has_no_file()
        {
            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeTrue();

            Mocker.GetMock<ICachedIndexerSettingsProvider>().Verify(s => s.GetSettings(It.IsAny<int>()), Times.Never());
        }
    }
}
