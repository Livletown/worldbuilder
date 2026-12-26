// CountWords.cs (subset 3.7 Look)
//
// WHAT: a number followed by its noun, in the singular or the plural:
// "1 province", "2 provinces", "3 cities".
// WHY: "province(s)" is harder to read than either, and writing the two
// forms by hand at every place is easy to forget.

using System;
using System.Globalization;

namespace Worldbuilder.Presentation.Look;

/// <summary>Counts in words (see the file header).</summary>
public static class CountWords
{
    /// <summary>
    /// A number and its noun. Example: <c>CountWords.Of(3, "city")</c> gives "3 cities".
    /// </summary>
    /// <param name="count">How many.</param>
    /// <param name="noun">The noun in the singular.</param>
    /// <returns>Both, separated by a space.</returns>
    public static string Of(int count, string noun)
    {
        return count.ToString("N0", CultureInfo.CurrentCulture) + " " + (count == 1 ? noun : PluralOf(noun));
    }

    /// <summary>
    /// The plural of a regular noun: "city" gives "cities", "holder" gives "holders".
    /// </summary>
    /// <param name="noun">The noun in the singular.</param>
    /// <returns>The plural.</returns>
    public static string PluralOf(string noun)
    {
        ArgumentNullException.ThrowIfNull(noun);
        bool endsInY = noun.Length > 1 && noun[noun.Length - 1] == 'y' && !"aeiou".Contains(noun[noun.Length - 2], StringComparison.Ordinal);
        return endsInY ? noun.Substring(0, noun.Length - 1) + "ies" : noun + "s";
    }
}
