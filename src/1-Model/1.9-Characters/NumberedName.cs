// NumberedName.cs
//
// WHAT: where the number of a ruler goes in a name, and which part of the
// name two rulers must share to be numbered together.
//     "Harold"               shares "Harold",   gives Harold II
//     "Harold Karling"       shares "Harold",   gives Harold II Karling
//     "Philippe de Valois"   shares "Philippe", gives Philippe II de Valois
//     "Aldric the Old"       shares "Aldric",   gives Aldric II the Old
//     "John Paul"            shares "John Paul", so he is not a John
//
// HOW THE NAME IS CUT: the app has one box for the whole name, so the end
// is guessed. It begins at the name of the person's dynasty, when the name
// ends with it, or at a small word such as "of", "the" or "de" (inferred:
// the list below holds the usual ones of a few European languages; "al-"
// and "ar-" are left out on purpose, since "Abd al-Rahman" is one name).
//
// A NUMBER ALREADY TYPED: many authors have written "Harold II" in the box
// by hand. That number is read, it counts, and nothing is written twice.

using System;

namespace Worldbuilder.Model.Characters;

/// <summary>A name cut in two around the place of a ruler's number (see the file header).</summary>
/// <param name="First">The part shared by rulers numbered together, for example "Philippe".</param>
/// <param name="TypedNumber">The number the author typed in the name, or null for none.</param>
/// <param name="End">What follows the number, for example "de Valois" ("" for nothing).</param>
public sealed record NumberedName(string First, int? TypedNumber, string End)
{
    // Words that begin the end of a name. Capitals count, so that a second
    // name such as "Ben" or "Van" stays a name; "The" and "Of" are accepted too.
    private static readonly string[] SmallWords =
    {
        "of", "the", "Of", "The", "de", "du", "des", "del", "della", "di", "da", "le", "la", "von", "van", "der", "zu", "af", "av", "ibn", "bin", "ben",
    };

    /// <summary>Cuts a name (see the file header).</summary>
    /// <param name="name">The name as typed, for example "Harold II Karling".</param>
    /// <param name="dynasty">The name of the person's dynasty, "" for none.</param>
    /// <returns>The parts; First is "" only for an empty name.</returns>
    public static NumberedName Of(string name, string dynasty)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(dynasty);
        string[] words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int dynastyWords = 0;
        if (dynasty.Length > 0 && name.EndsWith(" " + dynasty, StringComparison.OrdinalIgnoreCase))
        {
            dynastyWords = dynasty.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        }

        // The end begins at the dynasty, or at a small word before it. The first word always stays.
        int end = Math.Max(1, words.Length - dynastyWords);
        for (int i = 1; i < end; i++)
        {
            if (IsSmallWord(words[i]))
            {
                end = i;
            }
        }

        if (words.Length == 0)
        {
            return new NumberedName("", null, "");
        }

        int? typed = end > 1 ? RomanNumbers.Read(words[end - 1]) : null;
        int first = typed == null ? end : end - 1;
        return new NumberedName(string.Join(' ', words[..first]), typed, string.Join(' ', words[end..]));
    }

    private static bool IsSmallWord(string word)
    {
        // "d'Anjou" and "d’Anjou" are one word with the small one inside.
        return Array.IndexOf(SmallWords, word) >= 0
            || word.StartsWith("d'", StringComparison.Ordinal) || word.StartsWith("d’", StringComparison.Ordinal);
    }

    /// <summary>
    /// The name with a number. Example: "Philippe de Valois" with "VI" gives
    /// "Philippe VI de Valois". A number typed by the author is replaced.
    /// </summary>
    /// <param name="number">The number as it should be read, "" for none.</param>
    /// <returns>The name.</returns>
    public string With(string number)
    {
        ArgumentNullException.ThrowIfNull(number);
        string text = number.Length > 0 ? First + " " + number : First;
        return End.Length > 0 ? text + " " + End : text;
    }
}
