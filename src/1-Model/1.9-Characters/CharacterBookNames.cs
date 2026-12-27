// CharacterBookNames.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the
// names of people as they are shown, with the nickname and the dynasty
// (format 1.35), and the number of a ruler (Harold II, RegnalNumbers.cs).
// Three forms:
//   - WholeNameOf(person): for lists, the map and messages. Someone with two
//     thrones may have two numbers: James VI and I;
//   - WholeNameOf(person, office): where one office is shown. James is then
//     James VI in Scotland and James I in England;
//   - ShortNameOf(person): without the dynasty, for the boxes of family trees.
//
// WHY IN THE BOOK: only the book knows a person's dynasty and who held an
// office before them. The rules of writing are in CharacterNames.cs.
//
// WHY THE NUMBERS ARE KEPT: a list asks for thousands of names at once. The
// numbers are counted the first time one is asked for, then kept: a book
// never changes, so they stay right.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The part of the book that writes people's names (see the file header).</summary>
public sealed partial class CharacterBook
{
    // Person -> their number in each office that gives them one, in the order they came to these offices.
    private Dictionary<string, List<(string FunctionId, int Number)>>? regnalNumbers;

    /// <summary>
    /// The whole name of a person. Examples: <c>Charles II “The Bold” Karling</c>,
    /// or only <c>Charles</c> for someone without a number or a nickname.
    /// </summary>
    /// <param name="person">The person.</param>
    /// <returns>The text to show, never empty.</returns>
    public string WholeNameOf(Character person)
    {
        ArgumentNullException.ThrowIfNull(person);
        return CharacterNames.Write(person.Name, NumbersInWords(person.Id), person.Nickname, DynastyNameOf(person));
    }

    /// <summary>The whole name of a person as the holder of one office: only the number they have there.</summary>
    /// <param name="person">The person.</param>
    /// <param name="functionId">The office.</param>
    /// <returns>The text to show, never empty.</returns>
    public string WholeNameOf(Character person, string functionId)
    {
        ArgumentNullException.ThrowIfNull(person);
        int? number = NumberOf(person.Id, functionId);
        return CharacterNames.Write(person.Name, number == null ? "" : RomanNumbers.Write(number.Value), person.Nickname, DynastyNameOf(person));
    }

    /// <summary>The name of a person without the dynasty, for narrow places. Example: <c>Charles II “The Bold”</c>.</summary>
    /// <param name="person">The person.</param>
    /// <returns>The text to show, never empty.</returns>
    public string ShortNameOf(Character person)
    {
        ArgumentNullException.ThrowIfNull(person);

        // A dynasty typed in the name stays: only a dynasty that the app would add is left out.
        string named = CharacterNames.WithNumber(person.Name, NumbersInWords(person.Id), DynastyNameOf(person));
        return CharacterNames.Write(named, person.Nickname, "");
    }

    /// <summary>
    /// The name to sort by: the number in digits, so that lists put Harold IX
    /// after Harold V. Example: <c>Harold 9 “The Bold”</c>.
    /// </summary>
    /// <param name="person">The person.</param>
    /// <returns>A text for sorting only, never shown.</returns>
    public string SortNameOf(Character person)
    {
        ArgumentNullException.ThrowIfNull(person);
        List<(string FunctionId, int Number)> numbers = RegnalNumbersOf(person.Id);
        return SortName(person, numbers.Count > 0 ? numbers[0].Number : null);
    }

    /// <summary>The name to sort by among the holders of one office: with the number they have there.</summary>
    /// <param name="person">The person.</param>
    /// <param name="functionId">The office.</param>
    /// <returns>A text for sorting only, never shown.</returns>
    public string SortNameOf(Character person, string functionId)
    {
        ArgumentNullException.ThrowIfNull(person);
        return SortName(person, NumberOf(person.Id, functionId));
    }

    // A number typed in the name counts before the one the app found.
    private string SortName(Character person, int? counted)
    {
        string dynasty = DynastyNameOf(person);
        NumberedName name = NumberedName.Of(person.Name, dynasty);
        string digits = (name.TypedNumber ?? counted)?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "";
        return CharacterNames.Write(name.With(digits), person.Nickname, dynasty);
    }

    /// <summary>The number of a person among the holders of an office who share their name.</summary>
    /// <param name="characterId">The person.</param>
    /// <param name="functionId">The office.</param>
    /// <returns>For example 2 for Harold II, or null for no number.</returns>
    public int? NumberOf(string characterId, string functionId)
    {
        foreach ((string office, int number) in RegnalNumbersOf(characterId))
        {
            if (office == functionId)
            {
                return number;
            }
        }

        return null;
    }

    private string DynastyNameOf(Character person)
    {
        return FindLineage(person.LineageId)?.Name ?? "";
    }

    // "II", "VI and I", "V, I and IV", or "". The same number in two offices is written once.
    private string NumbersInWords(string characterId)
    {
        List<string> words = new List<string>();
        foreach ((string _, int number) in RegnalNumbersOf(characterId))
        {
            string word = RomanNumbers.Write(number);
            if (!words.Contains(word))
            {
                words.Add(word);
            }
        }

        return words.Count <= 1 ? string.Join("", words) : string.Join(", ", words.GetRange(0, words.Count - 1)) + " and " + words[words.Count - 1];
    }

    private List<(string FunctionId, int Number)> RegnalNumbersOf(string characterId)
    {
        regnalNumbers ??= CountRegnalNumbers();
        return regnalNumbers.TryGetValue(characterId, out List<(string FunctionId, int Number)>? found) ? found : new List<(string FunctionId, int Number)>();
    }

    private Dictionary<string, List<(string FunctionId, int Number)>> CountRegnalNumbers()
    {
        Dictionary<string, List<(string FunctionId, int Number)>> all = new Dictionary<string, List<(string FunctionId, int Number)>>(StringComparer.Ordinal);
        foreach (StateFunction function in functions)
        {
            foreach ((string characterId, int number) in RegnalNumbers.Of(this, function))
            {
                if (!all.TryGetValue(characterId, out List<(string FunctionId, int Number)>? list))
                {
                    list = new List<(string FunctionId, int Number)>();
                    all.Add(characterId, list);
                }

                list.Add((function.Id, number));
            }
        }

        // James was king of Scots first: VI and I. Offices taken at the same number stay in the order they were made.
        foreach ((string characterId, List<(string FunctionId, int Number)> list) in all)
        {
            if (list.Count > 1)
            {
                List<(string FunctionId, int Number)> made = new List<(string FunctionId, int Number)>(list);
                list.Sort((a, b) =>
                {
                    int byStart = FirstStart(characterId, a.FunctionId).CompareTo(FirstStart(characterId, b.FunctionId));
                    return byStart != 0 ? byStart : made.IndexOf(a).CompareTo(made.IndexOf(b));
                });
            }
        }

        return all;
    }

    // When a person first came to an office (minus infinity when not known).
    private double FirstStart(string characterId, string functionId)
    {
        return HoldingsInOrder(functionId).Find(holding => holding.CharacterId == characterId)?.Start ?? double.NegativeInfinity;
    }
}
