using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.SmartCollections.Services;

namespace Jellyfin.Plugin.SmartCollections.Configuration
{
    /// <summary>
    /// Represents a tag-title pair configuration for a smart collection.
    /// </summary>
    public class TagTitlePair
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TagTitlePair"/> class.
        /// Parameterless constructor required for XML serialization.
        /// </summary>
        public TagTitlePair()
        {
            Tag = string.Empty;
            Title = "Smart Collection";
            MatchingMode = TagMatchingMode.Or;
            FilterTag = string.Empty;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TagTitlePair"/> class.
        /// </summary>
        /// <param name="tag">The tag or comma-separated tags.</param>
        /// <param name="title">Optional custom title.</param>
        /// <param name="matchingMode">The matching mode for multiple tags.</param>
        public TagTitlePair(string tag, string? title = null, TagMatchingMode matchingMode = TagMatchingMode.Or)
        {
            Tag = tag;
            Title = title ?? GetDefaultTitle(tag);
            MatchingMode = matchingMode;
            FilterTag = string.Empty;
        }

        /// <summary>
        /// Gets or sets the tag or comma-separated tags.
        /// A tag prefixed with <c>!</c> (e.g. <c>!anime</c>) excludes items carrying it.
        /// </summary>
        public string Tag { get; set; }

        /// <summary>
        /// Gets or sets the custom title for the collection.
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Gets or sets the matching mode for multiple tags.
        /// </summary>
        public TagMatchingMode MatchingMode { get; set; }

        /// <summary>
        /// Gets or sets optional comma-separated filter tags.
        /// When set, items must also match at least one of these tags.
        /// </summary>
        public string FilterTag { get; set; }

        /// <summary>
        /// Splits the comma-separated tag string into individual tags to include.
        /// Tags prefixed with <c>!</c> are exclusions and <c>type:</c> terms are media types; neither is returned here.
        /// </summary>
        /// <returns>An array of trimmed, non-empty tag strings.</returns>
        public string[] GetTagsArray()
        {
            return SplitTags(Tag).Where(IsMatchingTerm).ToArray();
        }

        /// <summary>
        /// Splits the comma-separated filter tag string into individual tags to include.
        /// Tags prefixed with <c>!</c> are exclusions and <c>type:</c> terms are media types; neither is returned here.
        /// </summary>
        /// <returns>An array of trimmed, non-empty filter tag strings.</returns>
        public string[] GetFilterTagsArray()
        {
            return SplitTags(FilterTag).Where(IsMatchingTerm).ToArray();
        }

        /// <summary>
        /// Gets the tags prefixed with <c>!</c> on either the tag line or the filter line.
        /// Items carrying any of these tags are removed from the collection.
        /// </summary>
        /// <returns>An array of trimmed, non-empty excluded tag strings without the <c>!</c> prefix.</returns>
        public string[] GetExcludedTagsArray()
        {
            return SplitTags(Tag)
                .Concat(SplitTags(FilterTag))
                .Where(IsExclusion)
                .Select(t => t[1..].Trim())
                .Where(t => !string.IsNullOrEmpty(t) && !MediaTypeTerm.IsTypeTerm(t))
                .ToArray();
        }

        /// <summary>
        /// Gets the kinds of item the collection may hold, from <c>type:</c> terms on either line.
        /// Without any, every kind is allowed; <c>!type:</c> terms remove a kind.
        /// </summary>
        /// <returns>The allowed kinds of item.</returns>
        public BaseItemKind[] GetMediaTypes()
        {
            var terms = SplitTags(Tag).Concat(SplitTags(FilterTag)).ToArray();
            var included = ParseTypes(terms.Where(t => !IsExclusion(t)));
            var excluded = ParseTypes(terms.Where(IsExclusion).Select(t => t[1..]));
            var allowed = included.Length > 0 ? included : MediaTypeTerm.AllKinds;
            return allowed.Except(excluded).ToArray();
        }

        /// <summary>
        /// Gets <c>type:</c> terms on either line that name no known kind of item (e.g. a typo such as <c>type:moive</c>).
        /// </summary>
        /// <returns>The unrecognised type terms, as written.</returns>
        public string[] GetUnknownMediaTypes()
        {
            return SplitTags(Tag).Concat(SplitTags(FilterTag))
                .Select(t => IsExclusion(t) ? t[1..].Trim() : t)
                .Where(t => MediaTypeTerm.IsTypeTerm(t) && !MediaTypeTerm.TryParse(t, out _))
                .ToArray();
        }

        private static BaseItemKind[] ParseTypes(IEnumerable<string> terms)
        {
            return terms
                .Select(t => MediaTypeTerm.TryParse(t, out var kind) ? kind : (BaseItemKind?)null)
                .OfType<BaseItemKind>()
                .Distinct()
                .ToArray();
        }

        private static bool IsExclusion(string tag)
        {
            return tag.StartsWith('!');
        }

        private static bool IsMatchingTerm(string tag)
        {
            return !IsExclusion(tag) && !MediaTypeTerm.IsTypeTerm(tag);
        }

        /// <summary>
        /// Splits a comma-separated tag string into individual tags.
        /// </summary>
        /// <param name="tag">The comma-separated tag string.</param>
        /// <returns>An array of trimmed, non-empty tag strings.</returns>
        private static string[] SplitTags(string? tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return Array.Empty<string>();
            }

            return tag.Split(',')
                .Select(t => t.Trim())
                .Where(t => !string.IsNullOrEmpty(t))
                .ToArray();
        }

        private static string GetDefaultTitle(string tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return "Smart Collection";
            }

            // Title after the first included tag, skipping any !excluded ones and type: terms
            string firstTag = SplitTags(tag).FirstOrDefault(IsMatchingTerm) ?? string.Empty;
            return firstTag.Length > 0
                ? char.ToUpper(firstTag[0], CultureInfo.InvariantCulture) + firstTag[1..] + " Smart Collection"
                : "Smart Collection";
        }
    }
}
