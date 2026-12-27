// ObjectListing.cs (subset 3.5 Object lists)
//
// WHAT: which rows of a list match the search, and in which order they are
// shown:
//   - a row matches when EVERY word typed is found in its name, its detail,
//     what it lies in, its tags or its notes; capitals and accents do not
//     count ("eloise 1032" finds "Éloïse (1032 – 1080)");
//   - favourites always come first, then the order chosen; equal rows keep
//     the order they were given in, so a list never shuffles.
//
// WHY APART FROM THE CONTROL: plain code, tested without a window.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>One order a list can be sorted in.</summary>
/// <param name="Name">Its name in the "Sort by" list, for example "Name (A to Z)".</param>
/// <param name="Compare">Compares two rows; null keeps the order the rows are given in.</param>
public sealed record ListOrder(string Name, Comparison<ObjectRow>? Compare)
{
    /// <summary>By name, A to Z.</summary>
    public static readonly ListOrder NameAToZ = new ListOrder("Name (A to Z)", (a, b) => ObjectListing.CompareNames(a.Name, b.Name));

    /// <summary>By name, Z to A.</summary>
    public static readonly ListOrder NameZToA = new ListOrder("Name (Z to A)", (a, b) => ObjectListing.CompareNames(b.Name, a.Name));

    /// <summary>Used most recently first; never used ones last, by name.</summary>
    public static readonly ListOrder LastUsed = new ListOrder("Last used", (a, b) => ThenByName(b.LastUsed.CompareTo(a.LastUsed), a, b));

    /// <summary>The order the rows are given in: the order the objects were made.</summary>
    public static readonly ListOrder Made = new ListOrder("Order made", null);

    /// <summary>By the name of what they lie in, then by name.</summary>
    /// <param name="name">The order's name, for example "Larger group".</param>
    /// <returns>The order.</returns>
    public static ListOrder ByLarger(string name)
    {
        return new ListOrder(name, (a, b) => ThenByName(ObjectListing.CompareNames(a.LargerName, b.LargerName), a, b));
    }

    /// <summary>By date (unknown dates last), then by name.</summary>
    /// <param name="name">The order's name, for example "Birth".</param>
    /// <returns>The order.</returns>
    public static ListOrder ByDate(string name)
    {
        return new ListOrder(name, (a, b) => ThenByName((a.Date ?? double.MaxValue).CompareTo(b.Date ?? double.MaxValue), a, b));
    }

    private static int ThenByName(int result, ObjectRow a, ObjectRow b)
    {
        return result != 0 ? result : ObjectListing.CompareNames(a.Name, b.Name);
    }
}

/// <summary>Searches and sorts the rows of a list (see the file header).</summary>
public static class ObjectListing
{
    /// <summary>The rows that hold every word of the search (all rows for an empty search).</summary>
    /// <param name="rows">The rows, in order.</param>
    /// <param name="search">The text typed, for example "robert 1032".</param>
    /// <returns>A new list, in the same order.</returns>
    public static List<ObjectRow> Matching(IReadOnlyList<ObjectRow> rows, string search)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(search);
        string[] words = Plain(search).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return new List<ObjectRow>(rows);
        }

        List<ObjectRow> found = new List<ObjectRow>();
        foreach (ObjectRow row in rows)
        {
            if (HoldsAll(row.Name + " " + row.Detail + " " + row.LargerName + " " + string.Join(" ", row.Tags) + " " + row.SearchText, words))
            {
                found.Add(row);
            }
        }

        return found;
    }

    /// <summary>True when a text holds every word of a search, in any order; an empty search fits every text.</summary>
    /// <param name="text">The text, for example the name of a person.</param>
    /// <param name="search">The text typed, for example "charles karling".</param>
    /// <returns>True when it fits.</returns>
    public static bool MatchesWords(string text, string search)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(search);
        return HoldsAll(text, Plain(search).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    // The words are already plain (see Plain).
    private static bool HoldsAll(string text, string[] words)
    {
        string plain = Plain(text);
        return Array.TrueForAll(words, word => plain.Contains(word, StringComparison.Ordinal));
    }

    /// <summary>The rows in an order, favourites first.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="order">The order.</param>
    /// <returns>A new list.</returns>
    public static List<ObjectRow> Sorted(IReadOnlyList<ObjectRow> rows, ListOrder order)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(order);

        // List.Sort may swap equal rows; the place in the list decides then.
        int[] places = new int[rows.Count];
        for (int i = 0; i < places.Length; i++)
        {
            places[i] = i;
        }

        Array.Sort(places, (first, second) =>
        {
            ObjectRow a = rows[first];
            ObjectRow b = rows[second];
            if (a.Favourite != b.Favourite)
            {
                return a.Favourite ? -1 : 1;
            }

            int result = order.Compare == null ? 0 : order.Compare(a, b);
            return result != 0 ? result : first.CompareTo(second);
        });

        List<ObjectRow> sorted = new List<ObjectRow>(rows.Count);
        foreach (int place in places)
        {
            sorted.Add(rows[place]);
        }

        return sorted;
    }

    /// <summary>
    /// Compares two names as a reader sorts them: capitals do not count, and
    /// numbers inside names go by value ("County 2" before "County 10").
    /// </summary>
    /// <param name="a">The first name.</param>
    /// <param name="b">The second name.</param>
    /// <returns>Below 0, 0 or above 0, as <c>string.Compare</c>.</returns>
    public static int CompareNames(string a, string b)
    {
        return string.Compare(a, b, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);
    }

    // Lower case without accents: "Éloïse" becomes "eloise". The accents are
    // split from their letters (Unicode "form D") and dropped. Double quotation
    // marks are dropped too: typing "The Bold" finds the nickname “The Bold”.
    private static string Plain(string text)
    {
        StringBuilder plain = new StringBuilder(text.Length);
        foreach (char letter in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark && letter != '"' && letter != '“' && letter != '”')
            {
                plain.Append(char.ToLowerInvariant(letter));
            }
        }

        return plain.ToString();
    }
}
