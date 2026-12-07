using System;
using System.Collections.Generic;
using System.Linq;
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
using Reqnroll;

namespace Jellyfin.Plugin.SmartCollections.AcceptanceTests.StepDefinitions
{
    /// <summary>
    /// Step definitions for <c>type:</c> terms (issue #42), run through the real sync service.
    /// </summary>
    [Binding]
    public class MediaTypeSteps
    {
        private readonly ICollectionManager _collectionManager = Substitute.For<ICollectionManager>();
        private readonly ILibraryManager _libraryManager = Substitute.For<ILibraryManager>();
        private readonly ILibraryQueryService _query = Substitute.For<ILibraryQueryService>();
        private readonly Dictionary<string, BaseItem> _items = new Dictionary<string, BaseItem>();
        private TagTitlePair _pair = new TagTitlePair();
        private BoxSet? _collection;

        public MediaTypeSteps()
        {
            _query.GetMovies(Arg.Any<string>(), null).Returns(new List<Movie>());
            _query.GetSeries(Arg.Any<string>(), null).Returns(new List<Series>());
            _query.GetEpisodes(Arg.Any<string>()).Returns(new List<Episode>());
        }

        [Given("a {string} collection with tags {string} in OR mode")]
        public void GivenACollectionInOrMode(string title, string tags)
        {
            _pair = new TagTitlePair(tags, title);
        }

        [Given("a {string} collection with tags {string} filtered by {string}")]
        public void GivenACollectionWithFilter(string title, string tags, string filter)
        {
            _pair = new TagTitlePair(tags, title) { FilterTag = filter };
        }

        [Given("the library has a movie, a series and an episode tagged {string}")]
        public void GivenTheLibraryHasEveryKindTagged(string tag)
        {
            var movie = new Movie { Name = "Hocus Pocus", Id = Guid.NewGuid() };
            var series = new Series { Name = "Goosebumps", Id = Guid.NewGuid() };
            var episode = new Episode { Name = "Treehouse of Horror", Id = Guid.NewGuid() };
            _items["movie"] = movie;
            _items["series"] = series;
            _items["episode"] = episode;
            _query.GetMovies(tag, null).Returns(new[] { movie });
            _query.GetSeries(tag, null).Returns(new[] { series });
            _query.GetEpisodes(tag).Returns(new[] { episode });
        }

        [When("the smart collection sync service runs")]
        public async Task WhenTheSyncServiceRuns()
        {
            var config = Substitute.For<IPluginConfigurationProvider>();
            config.GetTagTitlePairs().Returns(new List<TagTitlePair> { _pair });
            BaseItem.LibraryManager = _libraryManager;
            _libraryManager.GetItemList(Arg.Any<InternalItemsQuery>()).Returns(new List<BaseItem>());
            _collection = new BoxSet { Name = _pair.Title, Id = Guid.NewGuid() };
            _collectionManager.CreateCollectionAsync(Arg.Any<CollectionCreationOptions>()).Returns(_collection);

            var sut = new SmartCollectionSyncService(
                _collectionManager,
                _libraryManager,
                _query,
                Substitute.For<ICollectionImageService>(),
                config,
                Substitute.For<ILogger<SmartCollectionSyncService>>());
            await sut.ExecuteAsync().ConfigureAwait(false);
        }

        [Then("the {string} collection should hold only the {word}")]
        public async Task ThenTheCollectionHoldsOnly(string title, string kind)
        {
            await _collectionManager.Received(1).CreateCollectionAsync(
                Arg.Is<CollectionCreationOptions>(o => o.Name == title)).ConfigureAwait(false);
            var expected = _items[kind].Id;
            await _collectionManager.Received(1).AddToCollectionAsync(
                _collection!.Id,
                Arg.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { expected }))).ConfigureAwait(false);
        }
    }
}
