using FluentAssertions;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.SmartCollections.Configuration;
using Jellyfin.Plugin.SmartCollections.Services;
using Xunit;

namespace Jellyfin.Plugin.SmartCollections.Tests
{
    /// <summary>
    /// Tests for <see cref="MediaTypeTerm"/> and how <see cref="TagTitlePair"/> reads type terms.
    /// </summary>
    public class MediaTypeTermTests
    {
        [Theory]
        [InlineData("type:movie", BaseItemKind.Movie)]
        [InlineData("type:movies", BaseItemKind.Movie)]
        [InlineData("type:film", BaseItemKind.Movie)]
        [InlineData("TYPE:Films", BaseItemKind.Movie)]
        [InlineData(" type: movie ", BaseItemKind.Movie)]
        [InlineData("type:series", BaseItemKind.Series)]
        [InlineData("type:show", BaseItemKind.Series)]
        [InlineData("type:shows", BaseItemKind.Series)]
        [InlineData("type:tv", BaseItemKind.Series)]
        [InlineData("type:episode", BaseItemKind.Episode)]
        [InlineData("type:episodes", BaseItemKind.Episode)]
        public void TryParse_KnownType_ReturnsKind(string term, BaseItemKind expected)
        {
            MediaTypeTerm.TryParse(term, out var kind).Should().BeTrue();
            kind.Should().Be(expected);
        }

        [Theory]
        [InlineData("type:moive")]
        [InlineData("type:")]
        [InlineData("movie")]
        [InlineData("typed:movie")]
        [InlineData("")]
        public void TryParse_NotAKnownType_ReturnsFalse(string term)
        {
            MediaTypeTerm.TryParse(term, out _).Should().BeFalse();
        }

        [Theory]
        [InlineData("type:movie", true)]
        [InlineData("type:moive", true)]
        [InlineData("movie", false)]
        [InlineData("prototype:movie", false)]
        public void IsTypeTerm_ChecksPrefixOnly(string term, bool expected)
        {
            MediaTypeTerm.IsTypeTerm(term).Should().Be(expected);
        }

        [Fact]
        public void GetMediaTypes_NoTypeTerms_AllowsEveryKind()
        {
            var pair = new TagTitlePair("halloween, spooky");

            pair.GetMediaTypes().Should().BeEquivalentTo(
                new[] { BaseItemKind.Movie, BaseItemKind.Series, BaseItemKind.Episode });
            pair.GetTagsArray().Should().Equal("halloween", "spooky");
        }

        [Fact]
        public void GetMediaTypes_TypeOnTagLine_LimitsKindsAndIsNotATag()
        {
            var pair = new TagTitlePair("halloween, spooky, creepy, type:movie");

            pair.GetMediaTypes().Should().Equal(BaseItemKind.Movie);
            pair.GetTagsArray().Should().Equal("halloween", "spooky", "creepy");
        }

        [Fact]
        public void GetMediaTypes_TypesOnFilterLine_AreCombinedAndNotFilterTags()
        {
            var pair = new TagTitlePair("halloween") { FilterTag = "type:movie, type:shows" };

            pair.GetMediaTypes().Should().BeEquivalentTo(new[] { BaseItemKind.Movie, BaseItemKind.Series });
            pair.GetFilterTagsArray().Should().BeEmpty();
        }

        [Fact]
        public void GetMediaTypes_ExcludedType_RemovesThatKindOnly()
        {
            var pair = new TagTitlePair("halloween, !type:series, !kids");

            pair.GetMediaTypes().Should().BeEquivalentTo(new[] { BaseItemKind.Movie, BaseItemKind.Episode });
            pair.GetExcludedTagsArray().Should().Equal("kids");
        }

        [Fact]
        public void GetMediaTypes_TypeIncludedAndExcluded_AllowsNothing()
        {
            var pair = new TagTitlePair("halloween, type:movie, !type:movie");

            pair.GetMediaTypes().Should().BeEmpty();
        }

        [Fact]
        public void GetUnknownMediaTypes_ReturnsTyposFromBothLines()
        {
            var pair = new TagTitlePair("halloween, type:moive") { FilterTag = "!type:serie, type:movie" };

            pair.GetUnknownMediaTypes().Should().Equal("type:moive", "type:serie");
            pair.GetMediaTypes().Should().Equal(BaseItemKind.Movie);
        }

        [Fact]
        public void GetUnknownMediaTypes_OnlyUnknownType_AllowsEveryKind()
        {
            var pair = new TagTitlePair("halloween, type:moive");

            pair.GetMediaTypes().Should().HaveCount(3);
            pair.GetTagsArray().Should().Equal("halloween");
        }

        [Fact]
        public void DefaultTitle_SkipsLeadingTypeTerm()
        {
            var pair = new TagTitlePair("type:movie, halloween");

            pair.Title.Should().Be("Halloween Smart Collection");
        }
    }
}
