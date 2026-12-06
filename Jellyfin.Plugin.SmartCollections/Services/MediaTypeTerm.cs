using System;
using System.Collections.Generic;
using Jellyfin.Data.Enums;

namespace Jellyfin.Plugin.SmartCollections.Services
{
    /// <summary>
    /// Recognises media type terms such as <c>type:movie</c>, <c>type:series</c> or <c>type:episode</c>.
    /// Unlike other terms they do not match items: they limit which kinds of item a collection may hold,
    /// whichever line they are on and whatever the matching mode.
    /// </summary>
    public static class MediaTypeTerm
    {
        private const string Prefix = "type:";

        private static readonly Dictionary<string, BaseItemKind> Kinds = new Dictionary<string, BaseItemKind>(StringComparer.OrdinalIgnoreCase)
        {
            ["movie"] = BaseItemKind.Movie,
            ["movies"] = BaseItemKind.Movie,
            ["film"] = BaseItemKind.Movie,
            ["films"] = BaseItemKind.Movie,
            ["series"] = BaseItemKind.Series,
            ["show"] = BaseItemKind.Series,
            ["shows"] = BaseItemKind.Series,
            ["tv"] = BaseItemKind.Series,
            ["episode"] = BaseItemKind.Episode,
            ["episodes"] = BaseItemKind.Episode,
        };

        /// <summary>
        /// Gets every kind of item a smart collection can hold.
        /// </summary>
        public static IReadOnlyList<BaseItemKind> AllKinds { get; } =
            new[] { BaseItemKind.Movie, BaseItemKind.Series, BaseItemKind.Episode };

        /// <summary>
        /// Checks whether a term is written as a media type term (<c>type:</c> prefix), valid or not.
        /// </summary>
        /// <param name="term">The term from a tag line, without any <c>!</c> prefix.</param>
        /// <returns><c>true</c> when the term starts with <c>type:</c>.</returns>
        public static bool IsTypeTerm(string term)
        {
            return term.TrimStart().StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tries to read the kind of item a media type term names.
        /// </summary>
        /// <param name="term">The term, e.g. <c>type:movie</c> or <c>type: shows</c>.</param>
        /// <param name="kind">The kind of item named by the term.</param>
        /// <returns><c>true</c> when the term names a known kind of item.</returns>
        public static bool TryParse(string term, out BaseItemKind kind)
        {
            kind = default;
            if (!IsTypeTerm(term))
            {
                return false;
            }

            var name = term.Trim()[Prefix.Length..].Trim();
            return Kinds.TryGetValue(name, out kind);
        }
    }
}
