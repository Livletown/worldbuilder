// TagList.cs
//
// WHAT: the rules for TAGS (format 1.11): short words the user puts on
// attributes and groups to organise them, for example "religion",
// "draft" or "old empire". A tag list is cleaned the same way everywhere:
// spaces at both ends removed, empty tags dropped, and a tag written twice
// (even with other capitals: "Draft" and "draft") kept once, the first one.
//
// WHY: the project owner's request after 0.18.0: with many groups and
// attributes, the user must be able to sort them by tags, and to hide
// some, by tag or one by one, so that long lists do not overwhelm.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Attributes;

/// <summary>Cleans and compares tag lists (see the file header). Example: <c>TagList.Clean(new[] { " Draft", "draft", "" })</c> gives ["Draft"].</summary>
public static class TagList
{
    /// <summary>An empty tag list.</summary>
    public static readonly IReadOnlyList<string> None = new string[0];

    /// <summary>A cleaned copy of a tag list (see the file header).</summary>
    /// <param name="tags">The tags, or null for none.</param>
    /// <returns>A new list, or <see cref="None"/> when nothing is left.</returns>
    public static IReadOnlyList<string> Clean(IEnumerable<string>? tags)
    {
        if (tags == null)
        {
            return None;
        }

        List<string> clean = new List<string>();
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string tag in tags)
        {
            string trimmed = tag == null ? "" : tag.Trim();
            if (trimmed.Length > 0 && seen.Add(trimmed))
            {
                clean.Add(trimmed);
            }
        }

        return clean.Count == 0 ? None : clean;
    }

    /// <summary>Reads tags typed in one box, separated by commas. Example: "religion, draft" gives ["religion", "draft"].</summary>
    /// <param name="text">What the user typed.</param>
    /// <returns>The cleaned tags.</returns>
    public static IReadOnlyList<string> FromText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Clean(text.Split(','));
    }

    /// <summary>Writes tags for one box, separated by a comma and a space.</summary>
    /// <param name="tags">The tags.</param>
    /// <returns>For example "religion, draft".</returns>
    public static string ToText(IReadOnlyList<string> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return string.Join(", ", tags);
    }

    /// <summary>True when a list holds a tag (capitals ignored).</summary>
    /// <param name="tags">The list.</param>
    /// <param name="tag">The tag looked for.</param>
    /// <returns>True when found.</returns>
    public static bool Has(IReadOnlyList<string> tags, string tag)
    {
        ArgumentNullException.ThrowIfNull(tags);
        ArgumentNullException.ThrowIfNull(tag);
        foreach (string one in tags)
        {
            if (string.Equals(one, tag.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A list with one tag added at its end, or taken away (capitals
    /// ignored). Several can be added at once, separated by commas, as in
    /// the boxes for tags: "exiled, noble".
    /// </summary>
    /// <param name="tags">The list.</param>
    /// <param name="tag">The tag, or the tags to add.</param>
    /// <param name="has">True to add it, false to take it away.</param>
    /// <returns>A new list, or the same one when nothing changes.</returns>
    public static IReadOnlyList<string> WithTag(IReadOnlyList<string> tags, string tag, bool has)
    {
        ArgumentNullException.ThrowIfNull(tags);
        ArgumentNullException.ThrowIfNull(tag);
        List<string> changed = new List<string>(tags);
        if (has)
        {
            changed.AddRange(FromText(tag));
        }
        else
        {
            changed.RemoveAll(one => string.Equals(one, tag.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        IReadOnlyList<string> clean = Clean(changed);  // a tag that was already there counts once
        return clean.Count == tags.Count ? tags : clean;
    }

    /// <summary>True when two lists hold the same tags in the same order.</summary>
    /// <param name="first">One list.</param>
    /// <param name="second">The other.</param>
    /// <returns>True when equal.</returns>
    public static bool Same(IReadOnlyList<string> first, IReadOnlyList<string> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        if (first.Count != second.Count)
        {
            return false;
        }

        for (int i = 0; i < first.Count; i++)
        {
            if (first[i] != second[i])
            {
                return false;
            }
        }

        return true;
    }
}
