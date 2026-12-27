// CharacterNames.cs
//
// WHAT: how the whole name of a person is written: the name, the nickname
// between quotation marks (format 1.35), then the name of the dynasty.
// Example: Charles, "The Bold", of the dynasty Karling:
//     Charles “The Bold” Karling
//
// THE RULES:
//   - without a nickname nothing changes: only the name, as before 0.83.0.
//     The dynasty is added only beside a nickname, since windows already
//     show it apart (a coloured dot, a band, a line "House Karling");
//   - some authors already write the dynasty in the name ("Charles
//     Karling"). It is then not written twice, and the nickname still goes
//     in the middle: Charles “The Bold” Karling, and before a small word:
//     Philippe “The Fortunate” de Valois;
//   - the number of a ruler (Harold II) comes before the nickname and the
//     dynasty: Charles II “The Bold” Karling. NumberedName.cs says where;
//   - the quotation marks are added here. Those typed around a nickname are
//     taken off (CleanNickname), so they never show twice. They are
//     the curved ones (“ ”): the title font of the app draws two straight
//     marks (") both as closing marks.
//
// WHY APART FROM Character.cs: a character knows only the ID of its
// dynasty; the name of the dynasty is in the book. Character.ShownName is
// the short form, without the dynasty and without the number, for messages
// that do not have the book at hand.

using System;

namespace Worldbuilder.Model.Characters;

/// <summary>Writes the names of people with their nicknames (see the file header).</summary>
public static class CharacterNames
{
    /// <summary>What is shown for a person who has neither a name nor a nickname.</summary>
    public const string NoName = "(no name)";

    // The marks taken off both ends of a typed nickname: straight, English, German and French ones.
    private static readonly char[] QuotationMarks = { '"', '“', '”', '„', '«', '»' };

    /// <summary>
    /// A nickname as it is kept: without spaces or quotation marks around it.
    /// Example: <c>CleanNickname(" \"The Bold\" ")</c> gives "The Bold".
    /// </summary>
    /// <param name="typed">The nickname as typed or read.</param>
    /// <returns>The nickname, "" when nothing is left.</returns>
    public static string CleanNickname(string typed)
    {
        ArgumentNullException.ThrowIfNull(typed);

        string text = typed.Trim();

        // Only a pair of marks goes: in <the "Bold"> the last mark belongs to a word inside.
        while (text.Length >= 2 && IsQuotationMark(text[0]) && IsQuotationMark(text[text.Length - 1]))
        {
            text = text.Substring(1, text.Length - 2).Trim();
        }

        return text;
    }

    private static bool IsQuotationMark(char letter)
    {
        return Array.IndexOf(QuotationMarks, letter) >= 0;
    }

    /// <summary>
    /// A name with its nickname, and the dynasty when there is a nickname.
    /// Examples: ("Charles", "The Bold", "Karling") gives <c>Charles “The Bold” Karling</c>;
    /// ("Charles", "The Bold", "") gives <c>Charles “The Bold”</c>;
    /// ("Charles", "", "Karling") gives <c>Charles</c>.
    /// </summary>
    /// <param name="name">The name, "" for none.</param>
    /// <param name="nickname">The nickname, "" for none.</param>
    /// <param name="dynasty">The name of the dynasty, without a label such as "House"; "" for none.</param>
    /// <returns>The text to show, never empty.</returns>
    public static string Write(string name, string nickname, string dynasty)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(nickname);
        ArgumentNullException.ThrowIfNull(dynasty);
        if (nickname.Length == 0)
        {
            return name.Length > 0 ? name : NoName;
        }

        // The dynasty may already be the end of the name (see the file header).
        string before = name;
        string after = dynasty;
        if (dynasty.Length > 0 && name.EndsWith(" " + dynasty, StringComparison.OrdinalIgnoreCase))
        {
            int start = name.Length - dynasty.Length;
            before = name.Substring(0, start).TrimEnd();
            after = name.Substring(start);
            MoveSmallWords(ref before, ref after);
        }
        else if (IsNamedAfter(dynasty, name))
        {
            after = "";
        }

        string text = "“" + nickname + "”";
        if (before.Length > 0)
        {
            text = before + " " + text;
        }

        return after.Length > 0 ? text + " " + after : text;
    }

    /// <summary>
    /// A name with its number, its nickname, and the dynasty when there is a nickname.
    /// Examples: ("Charles", "II", "The Bold", "Karling") gives <c>Charles II “The Bold” Karling</c>;
    /// ("Philippe de Valois", "VI", "", "Valois") gives <c>Philippe VI de Valois</c>.
    /// </summary>
    /// <param name="name">The name, "" for none.</param>
    /// <param name="number">The number in Roman numerals, or "VI and I"; "" for none.</param>
    /// <param name="nickname">The nickname, "" for none.</param>
    /// <param name="dynasty">The name of the dynasty, without a label such as "House"; "" for none.</param>
    /// <returns>The text to show, never empty.</returns>
    public static string Write(string name, string number, string nickname, string dynasty)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(dynasty);
        string numbered = WithNumber(name, number, dynasty);

        // Once numbered, the founder's name no longer looks like their dynasty's: leave the dynasty out here.
        return Write(numbered, nickname, numbered != name && IsNamedAfter(dynasty, name) ? "" : dynasty);
    }

    /// <summary>A name with a number, unless the author already typed one in it.</summary>
    /// <param name="name">The name, "" for none.</param>
    /// <param name="number">The number in Roman numerals, "" for none.</param>
    /// <param name="dynasty">The name of the dynasty (it may be the end of the name), "" for none.</param>
    /// <returns>The name.</returns>
    internal static string WithNumber(string name, string number, string dynasty)
    {
        ArgumentNullException.ThrowIfNull(number);
        if (number.Length == 0 || name.Length == 0)
        {
            return name;
        }

        NumberedName parts = NumberedName.Of(name, dynasty);
        return parts.TypedNumber == null ? parts.With(number) : name;
    }

    // The dynasty is the founder's own name: "Charles", or "of Charles" (LineageNamer.cs, subset 1.10).
    private static bool IsNamedAfter(string dynasty, string name)
    {
        return name.Equals(dynasty, StringComparison.OrdinalIgnoreCase) || dynasty.Equals("of " + name, StringComparison.OrdinalIgnoreCase);
    }

    // Words in small letters just before the dynasty belong to it:
    // "Philippe de" + "Valois" becomes "Philippe" + "de Valois". The first word stays.
    private static void MoveSmallWords(ref string before, ref string after)
    {
        int space = before.LastIndexOf(' ');
        while (space > 0 && char.IsLower(before[space + 1]))
        {
            after = before.Substring(space + 1) + " " + after;
            before = before.Substring(0, space).TrimEnd();
            space = before.LastIndexOf(' ');
        }
    }
}
