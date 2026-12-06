using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.SmartCollections.Configuration;
using Jellyfin.Plugin.SmartCollections.Services;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.SmartCollections.Tests
{
    /// <summary>
    /// Tests for <c>type:</c> terms in <see cref="SmartCollectionSyncService"/> (issue #42).
    /// </summary>
    [Collection("BaseItemStaticState")]
    public class MediaTypeSyncTests
    {
        private readonly ICollectionManager _collectionManager = Substitute.For<ICollectionManager>();
        private readonly ILibraryManager _libraryManager = Substitute.For<ILibraryManager>();
        private readonly ILibraryQueryService _query = Substitute.For<ILibraryQueryService>();
        private readonly IPluginConfigurationProvider _config = Substitute.For<IPluginConfigurationProvider>();
        private readonly ILogger<SmartCollectionSyncService> _logger = Substitute.For<ILogger<SmartCollectionSyncService>>();
        private readonly SmartCollectionSyncService _sut;

        private readonly Movie _movie = new Movie { Name = "Halloween", Id = Guid.NewGuid() };
        private readonly Series _series = new Series { Name = "Goosebumps", Id = Guid.NewGuid() };
        private readonly Episode _episode = new Episode { Name = "Treehouse of Horror", Id = Guid.NewGuid() };

        public MediaTypeSyncTests()
        {
            _logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);
            BaseItem.LibraryManager = _libraryManager;
            _libraryManager.GetItemList(Arg.Any<InternalItemsQuery>()).Returns(new List<BaseItem>());
            _collectionManager.CreateCollectionAsync(Arg.Any<CollectionCreationOptions>())
                .Returns(_ => new BoxSet { Name = "Halloween", Id = Guid.NewGuid() });
            _query.GetMovies(Arg.Any<string>(), null).Returns(new List<Movie>());
            _query.GetSeries(Arg.Any<string>(), null).Returns(new List<Series>());
            _query.GetEpisodes(Arg.Any<string>()).Returns(new List<Episode>());
            _sut = new SmartCollectionSyncService(
                _collectionManager,
                _libraryManager,
                _query,
                Substitute.For<ICollectionImageService>(),
                _config,
                _logger);
        }

        [Fact]
        public async Task OrMode_TypeMovie_KeepsOnlyMovies()
        {
            // The issue's example: halloween, spooky or creepy - but movies only
            SpookyLibrary("spooky");
            Configure(new TagTitlePair("halloween, spooky, creepy, type:movie", "Halloween"));

            await _sut.ExecuteAsync();

            await ExpectAdded(_movie);
            _query.DidNotReceive().GetMovies("type:movie", Arg.Any<Person?>());
            _query.DidNotReceive().GetEpisodes("type:movie");
        }

        [Fact]
        public async Task FilterLine_TypeMovie_KeepsOnlyMovies()
        {
            SpookyLibrary("halloween");
            Configure(new TagTitlePair("halloween, spooky", "Halloween") { FilterTag = "type:movie" });

            await _sut.ExecuteAsync();

            await ExpectAdded(_movie);
        }

        [Fact]
        public async Task AndMode_TypeSeries_IsNotAnAndTerm()
        {
            _query.GetMoviesWithAndMatching(Arg.Any<string[]>(), null).Returns(new[] { _movie });
            _query.GetSeriesWithAndMatching(Arg.Any<string[]>(), null).Returns(new[] { _series });
            _query.GetEpisodesWithAndMatching(Arg.Any<string[]>()).Returns(new[] { _episode });
            Configure(new TagTitlePair("halloween, kids, type:series", "Halloween", TagMatchingMode.And));

            await _sut.ExecuteAsync();

            await ExpectAdded(_series);
            _query.Received().GetSeriesWithAndMatching(
                Arg.Is<string[]>(t => t.SequenceEqual(new[] { "halloween", "kids" })), null);
        }

        [Fact]
        public async Task ExcludedType_DropsThatKind()
        {
            SpookyLibrary("spooky");
            Configure(new TagTitlePair("spooky, !type:episode", "Halloween"));

            await _sut.ExecuteAsync();

            await ExpectAdded(_movie, _series);
            _query.DidNotReceive().GetEpisodes("type:episode");
        }

        [Fact]
        public async Task UnknownType_LogsWarningAndKeepsEveryKind()
        {
            SpookyLibrary("spooky");
            Configure(new TagTitlePair("spooky, type:moive", "Halloween"));

            await _sut.ExecuteAsync();

            await ExpectAdded(_movie, _series, _episode);
            _logger.Received().Log(
                LogLevel.Warning,
                Arg.Any<EventId>(),
                Arg.Is<object>(o => o.ToString()!.Contains("type:moive", StringComparison.Ordinal)),
                null,
                Arg.Any<Func<object, Exception?, string>>());
        }

        [Fact]
        public async Task NoTypeTerm_KeepsEveryKind()
        {
            SpookyLibrary("spooky");
            Configure(new TagTitlePair("spooky", "Halloween"));

            await _sut.ExecuteAsync();

            await ExpectAdded(_movie, _series, _episode);
            _logger.DidNotReceive().Log(
                LogLevel.Warning,
                Arg.Any<EventId>(),
                Arg.Any<object>(),
                Arg.Any<Exception?>(),
                Arg.Any<Func<object, Exception?, string>>());
        }

        private void SpookyLibrary(string tag)
        {
            _query.GetMovies(tag, null).Returns(new[] { _movie });
            _query.GetSeries(tag, null).Returns(new[] { _series });
            _query.GetEpisodes(tag).Returns(new[] { _episode });
        }

        private void Configure(TagTitlePair pair)
        {
            _config.GetTagTitlePairs().Returns(new List<TagTitlePair> { pair });
        }

        private Task ExpectAdded(params BaseItem[] items)
        {
            var expected = items.Select(i => i.Id).OrderBy(i => i).ToArray();
            return _collectionManager.Received(1).AddToCollectionAsync(
                Arg.Any<Guid>(),
                Arg.Is<IEnumerable<Guid>>(ids => ids.OrderBy(i => i).SequenceEqual(expected)));
        }
    }
}
