// CharacterListing.cs (subset 3.3 Interface)
//
// WHAT: which characters a list shows, and in which order (format 1.13):
// one row per character (name, years, and the date shown's "alive, 34"),
// kept when the search text is found in the name, the years or the notes
// (letters compared without caring about capitals or accents, "Eloise"
// finds "Éloïse"), sorted by name, then by birth.
//
// WHY APART FROM THE WINDOWS: the Characters window and the "choose a
// person" window show the same list; the rules are plain code, tested
// without a window.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// One character as a list shows it. Example: <c>new CharacterRow("ch-1", "Robert", "1032 – 1080", "alive, 34", "")</c>.
/// </summary>
/// <param name="Id">The character's ID.</param>
/// <param name="Name">The name to show ("(no name)" for none).</param>
/// <param name="YearsText">Birth and death in words, "" when unknown.</param>
/// <param name="AliveText">How the character is ("alive, 34") at the filter's "Alive" date, else at the date shown; "" without either.</param>
/// <param name="SearchText">Extra text the search also looks in (the notes).</param>
public sealed record CharacterRow(string Id, string Name, string YearsText, string AliveText, string SearchText)
{
    /// <summary>The line shown in a list, for example "Robert (1032 – 1080) · alive, 34".</summary>
    public string Shown
    {
        get
        {
            string text = YearsText.Length > 0 ? Name + " (" + YearsText + ")" : Name;
            return AliveText.Length > 0 ? text + " · " + AliveText : text;
        }
    }
}

/// <summary>Builds and filters the rows of character lists (see the file header).</summary>
public static class CharacterListing
{
    /// <summary>One row per character, sorted by name then birth.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="shownNumber">The number at which "alive, 34" is told: the date shown, or the filter's "Alive" date, or null at the start.</param>
    /// <returns>A new list.</returns>
    public static List<CharacterRow> RowsOf(CharacterBook book, double? shownNumber)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<Character> people = new List<Character>(book.Characters);
        people.Sort((a, b) =>
        {
            int byName = string.Compare(a.ShownName, b.ShownName, StringComparison.CurrentCultureIgnoreCase);
            return byName != 0 ? byName : CharacterBook.CompareByBirth(a, b);
        });

        List<CharacterRow> rows = new List<CharacterRow>(people.Count);
        foreach (Character person in people)
        {
            string alive = shownNumber == null ? "" : LifeSpan.InWords(person, shownNumber.Value);
            rows.Add(new CharacterRow(person.Id, person.ShownName, person.YearsText, alive, person.Notes));
        }

        return rows;
    }

    /// <summary>The rows whose name, years or notes hold every word of the search (all rows for an empty search).</summary>
    /// <param name="rows">The rows, in order.</param>
    /// <param name="search">The text typed, for example "robert 1032".</param>
    /// <returns>A new list, in the same order.</returns>
    public static List<CharacterRow> Matching(IReadOnlyList<CharacterRow> rows, string search)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(search);
        string[] words = Plain(search).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List<CharacterRow> found = new List<CharacterRow>();
        foreach (CharacterRow row in rows)
        {
            string haystack = Plain(row.Name + " " + row.YearsText + " " + row.SearchText);
            bool all = true;
            foreach (string word in words)
            {
                all = all && haystack.Contains(word, StringComparison.Ordinal);
            }

            if (all)
            {
                found.Add(row);
            }
        }

        return found;
    }

    // Lower case without accents: "Éloïse" becomes "eloise". The accents are
    // split from their letters (Unicode "form D") and dropped.
    private static string Plain(string text)
    {
        StringBuilder plain = new StringBuilder(text.Length);
        foreach (char letter in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark)
            {
                plain.Append(char.ToLowerInvariant(letter));
            }
        }

        return plain.ToString();
    }
}
