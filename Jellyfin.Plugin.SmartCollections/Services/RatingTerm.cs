using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using MediaBrowser.Controller.Entities;

namespace Jellyfin.Plugin.SmartCollections.Services
{
    /// <summary>
    /// Recognises rating terms on a collection's tag line and applies them to a library query.
    /// Accepted forms: <c>rating&gt;=7.5</c> (community score out of 10), <c>critic&gt;=90</c>
    /// (critic score out of 100, an optional trailing <c>%</c> is allowed) and <c>rated:PG-13</c>
    /// (official/parental rating; the <c>rated:</c> prefix keeps tags such as "R" or "G" from being hijacked).
    /// </summary>
    public static partial class RatingTerm
    {
        private const double MaxCommunityRating = 10;
        private const double MaxCriticRating = 100;

        /// <summary>
        /// Tries to interpret a term as a rating term and, when it is one, narrows the query by it.
        /// </summary>
        /// <param name="term">The term from the tag line, e.g. <c>rating&gt;=7.5</c>, <c>critic&gt;=90</c> or <c>rated:PG-13</c>.</param>
        /// <param name="query">The query to narrow. It is left untouched when the term is not a rating term.</param>
        /// <returns><c>true</c> when the term is a rating term.</returns>
        public static bool TryApply(string term, InternalItemsQuery query)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                return false;
            }

            var trimmed = term.Trim();
            return TryApplyScore(trimmed, query) || TryApplyOfficialRating(trimmed, query);
        }

        /// <summary>
        /// Checks an item against the score thresholds set on a query.
        /// Jellyfin 12 silently ignores <see cref="InternalItemsQuery.MinCriticRating"/>, so query
        /// results must be re-checked here rather than trusted.
        /// </summary>
        /// <param name="item">The item returned by the query.</param>
        /// <param name="query">The query the rating term was applied to.</param>
        /// <returns><c>true</c> when the item meets every score threshold on the query.</returns>
        public static bool MeetsScores(BaseItem item, InternalItemsQuery query)
        {
            return MeetsMinimum(item.CommunityRating, query.MinCommunityRating)
                && MeetsMinimum(item.CriticRating, query.MinCriticRating);
        }

        private static bool MeetsMinimum(float? score, double? minimum)
        {
            return minimum is not double min || (score is float value && value >= min);
        }

        private static bool TryApplyScore(string term, InternalItemsQuery query)
        {
            var match = ScoreRegex().Match(term);
            if (!match.Success)
            {
                return false;
            }

            var score = double.Parse(match.Groups["score"].Value, CultureInfo.InvariantCulture);
            var isCritic = match.Groups["kind"].Value.Equals("critic", System.StringComparison.OrdinalIgnoreCase);
            if (score > (isCritic ? MaxCriticRating : MaxCommunityRating))
            {
                return false;
            }

            if (isCritic)
            {
                query.MinCriticRating = score;
            }
            else
            {
                query.MinCommunityRating = score;
            }

            return true;
        }

        private static bool TryApplyOfficialRating(string term, InternalItemsQuery query)
        {
            var match = OfficialRatingRegex().Match(term);
            if (!match.Success)
            {
                return false;
            }

            // Ratings are conventionally upper case ("TV-MA"), but keep the typed form too
            // so mixed-case values such as "Unrated" or "Approved" still match.
            var rating = match.Groups["rating"].Value.Trim();
            query.OfficialRatings = new[] { rating, rating.ToUpperInvariant() }.Distinct().ToArray();
            return true;
        }

        [GeneratedRegex(@"^(?<kind>rating|critic)\s*>=\s*(?<score>\d+(?:\.\d+)?)\s*%?$", RegexOptions.IgnoreCase)]
        private static partial Regex ScoreRegex();

        [GeneratedRegex(@"^rated\s*:\s*(?<rating>\S.*)$", RegexOptions.IgnoreCase)]
        private static partial Regex OfficialRatingRegex();
    }
}
