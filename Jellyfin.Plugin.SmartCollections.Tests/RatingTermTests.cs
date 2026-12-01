using FluentAssertions;
using Jellyfin.Plugin.SmartCollections.Services;
using MediaBrowser.Controller.Entities;
using Xunit;

namespace Jellyfin.Plugin.SmartCollections.Tests
{
    /// <summary>
    /// Tests for <see cref="RatingTerm"/>.
    /// </summary>
    public class RatingTermTests
    {
        [Theory]
        [InlineData("rating>=7.5", 7.5)]
        [InlineData("rating>=8", 8.0)]
        [InlineData(" Rating >= 6.25 ", 6.25)]
        [InlineData("RATING>=10", 10.0)]
        [InlineData("rating>=0", 0.0)]
        public void TryApply_CommunityRatingTerm_SetsMinCommunityRating(string term, double expected)
        {
            // Arrange
            var query = new InternalItemsQuery();

            // Act
            var applied = RatingTerm.TryApply(term, query);

            // Assert
            applied.Should().BeTrue();
            query.MinCommunityRating.Should().Be(expected);
            query.MinCriticRating.Should().BeNull();
            query.OfficialRatings.Should().BeEmpty();
        }

        [Theory]
        [InlineData("critic>=90", 90.0)]
        [InlineData("critic>=90%", 90.0)]
        [InlineData("Critic >= 75.5 %", 75.5)]
        [InlineData("critic>=100", 100.0)]
        public void TryApply_CriticRatingTerm_SetsMinCriticRating(string term, double expected)
        {
            // Arrange
            var query = new InternalItemsQuery();

            // Act
            var applied = RatingTerm.TryApply(term, query);

            // Assert
            applied.Should().BeTrue();
            query.MinCriticRating.Should().Be(expected);
            query.MinCommunityRating.Should().BeNull();
        }

        [Theory]
        [InlineData("rated:PG-13", new[] { "PG-13" })]
        [InlineData("rated:tv-ma", new[] { "tv-ma", "TV-MA" })]
        [InlineData("Rated : R", new[] { "R" })]
        [InlineData("rated:Unrated", new[] { "Unrated", "UNRATED" })]
        public void TryApply_OfficialRatingTerm_SetsOfficialRatings(string term, string[] expected)
        {
            // Arrange
            var query = new InternalItemsQuery();

            // Act
            var applied = RatingTerm.TryApply(term, query);

            // Assert
            applied.Should().BeTrue();
            query.OfficialRatings.Should().Equal(expected);
            query.MinCommunityRating.Should().BeNull();
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("R")]
        [InlineData("PG-13")]
        [InlineData("rating")]
        [InlineData("rating>7")]
        [InlineData("rating<=7")]
        [InlineData("rating>=")]
        [InlineData("rating>=abc")]
        [InlineData("rating>=11")]
        [InlineData("critic>=101")]
        [InlineData("rated:")]
        [InlineData("rated: ")]
        [InlineData("top rated")]
        [InlineData("1980s")]
        public void TryApply_NonRatingTerm_ReturnsFalseAndLeavesQueryUntouched(string term)
        {
            // Arrange
            var query = new InternalItemsQuery();

            // Act
            var applied = RatingTerm.TryApply(term, query);

            // Assert
            applied.Should().BeFalse();
            query.MinCommunityRating.Should().BeNull();
            query.MinCriticRating.Should().BeNull();
            query.OfficialRatings.Should().BeEmpty();
        }
    }
}
