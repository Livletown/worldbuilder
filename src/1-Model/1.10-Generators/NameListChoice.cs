// NameListChoice.cs
//
// WHAT: decides WHICH name list the Generate buttons use (spec 5.1):
//   1. a list named by a value of a category attribute (for example the
//      character's Culture "Runian" names the list "Runian names");
//   2. else, for a character, the list named by their lineage (or by an
//      older lineage it comes from);
//   3. else the default list of the library.
// When the user picks a list by hand beside a Generate button, none of this
// is asked: PickedByHand gives that list.
// The answer comes with a short reason in words ("Culture: Runian"), so
// the status line can say where a name came from.
//
// WHICH ATTRIBUTE (inferred, simpler than the spec's "an attribute the
// user chooses"): the user chooses it by giving its values a list in the
// attribute window. The first category attribute, in the order of the
// list of attributes, whose value names a list on this computer wins.
//
// WHICH VALUE OF A CHARACTER (inferred): the value at their birth when
// the birth number is known (a name is given at birth), else at the date
// shown. A person without a value takes their father's, then their
// mother's (a newborn usually has no culture typed yet).
//
// A LIST THAT IS NOT ON THIS COMPUTER (spec 5.3) is skipped, and the
// reason says so, so the user knows why another list was used.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>The list chosen and why, in words.</summary>
/// <param name="List">The list, or null when the library has no list at all.</param>
/// <param name="Reason">Why this list, for example "from Culture: Runian", or why there is none.</param>
public sealed record NameListPick(NameList? List, string Reason);

/// <summary>Decides which name list to use (see the file header).</summary>
public static class NameListChoice
{
    /// <summary>The words shown when the computer has no name list at all.</summary>
    public const string NoListYet = "There is no name list yet: make one with World > Name lists...";

    /// <summary>The list the user picked by hand, in place of the automatic choice.</summary>
    /// <param name="list">The list picked.</param>
    /// <returns>The list, with the reason "picked by you".</returns>
    public static NameListPick PickedByHand(NameList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        return new NameListPick(list, "picked by you");
    }

    /// <summary>The list for a character's first name.</summary>
    /// <param name="library">The lists of this computer.</param>
    /// <param name="book">The map's characters, lineages and character attributes.</param>
    /// <param name="person">The character to name.</param>
    /// <param name="shownNumber">The number of the date shown, used when the birth number is unknown.</param>
    /// <returns>The list and why.</returns>
    public static NameListPick ForCharacter(NameLibrary library, CharacterBook book, Character person, double shownNumber)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(person);
        double at = person.Birth.Number ?? shownNumber;
        List<string> missing = new List<string>();

        // 1. A value of a category character attribute: the person's own,
        //    else the father's, else the mother's.
        List<Character> whose = new List<Character> { person };
        AddIfFound(whose, book.Find(person.FatherId));
        AddIfFound(whose, book.Find(person.MotherId));
        foreach (AttributeDefinition attribute in book.CharacterAttributes)
        {
            if (attribute.Kind != AttributeKind.Category)
            {
                continue;
            }

            foreach (Character someone in whose)
            {
                CategoryChoice? choice = attribute.FindChoice(someone.ValueAt(attribute.Id, at)?.ChoiceId ?? "");
                if (choice == null)
                {
                    continue;  // no value: ask the next person
                }

                string reason = attribute.Name + ": " + choice.Name + (someone == person ? "" : " (from " + someone.Name + ")");
                NameList? list = FindOrNote(library, choice.NameList, reason, missing);
                if (list != null)
                {
                    return new NameListPick(list, "from " + reason);
                }

                break;  // the person has a value without a usable list: their parents' values do not count
            }
        }

        // 2. The person's lineage, then the older lineages it comes from.
        NameListPick? fromLineage = FromLineages(library, book, book.FindLineage(person.LineageId), missing);
        return fromLineage ?? FromDefault(library, missing);
    }

    /// <summary>The list for a lineage's name: the lineage's own list, an older lineage's, else the default.</summary>
    /// <param name="library">The lists of this computer.</param>
    /// <param name="book">The map's characters and lineages.</param>
    /// <param name="lineage">The lineage to name.</param>
    /// <returns>The list and why.</returns>
    public static NameListPick ForLineage(NameLibrary library, CharacterBook book, Lineage lineage)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(lineage);
        List<string> missing = new List<string>();
        return FromLineages(library, book, lineage, missing) ?? FromDefault(library, missing);
    }

    /// <summary>The list for a province's (or a city's) name: its category values, else the default.</summary>
    /// <param name="library">The lists of this computer.</param>
    /// <param name="values">The province attributes and values at the date shown.</param>
    /// <param name="ownerId">The province's (or city's) ID.</param>
    /// <returns>The list and why.</returns>
    public static NameListPick ForProvince(NameLibrary library, AttributeBook values, string ownerId)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(values);
        List<string> missing = new List<string>();
        foreach (AttributeDefinition attribute in values.Attributes)
        {
            if (attribute.Kind != AttributeKind.Category)
            {
                continue;
            }

            CategoryChoice? choice = attribute.FindChoice(values.ValueOf(attribute.Id, ownerId)?.ChoiceId ?? "");
            if (choice == null)
            {
                continue;
            }

            string reason = attribute.Name + ": " + choice.Name;
            NameList? list = FindOrNote(library, choice.NameList, reason, missing);
            if (list != null)
            {
                return new NameListPick(list, "from " + reason);
            }
        }

        return FromDefault(library, missing);
    }

    /// <summary>The list for a state's name: the default list (states have no values yet).</summary>
    /// <param name="library">The lists of this computer.</param>
    /// <returns>The list and why.</returns>
    public static NameListPick ForState(NameLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        return FromDefault(library, new List<string>());
    }

    // The first lineage, going up through older lineages (first parent
    // first, nearest first), whose list is on this computer; null when none.
    private static NameListPick? FromLineages(NameLibrary library, CharacterBook book, Lineage? start, List<string> missing)
    {
        Queue<Lineage> toVisit = new Queue<Lineage>();
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        if (start != null)
        {
            toVisit.Enqueue(start);
        }

        while (toVisit.Count > 0)
        {
            Lineage lineage = toVisit.Dequeue();
            if (!seen.Add(lineage.Id))
            {
                continue;  // two branches meeting again (a house of two lineages): visit once
            }

            string reason = "dynasty " + lineage.FullName;
            NameList? list = FindOrNote(library, lineage.NameList, reason, missing);
            if (list != null)
            {
                return new NameListPick(list, "from " + reason);
            }

            foreach (string parentId in lineage.ParentIds())
            {
                Lineage? parent = book.FindLineage(parentId);
                if (parent != null)
                {
                    toVisit.Enqueue(parent);
                }
            }
        }

        return null;
    }

    private static NameListPick FromDefault(NameLibrary library, List<string> missing)
    {
        NameList? list = library.DefaultList();
        string note = missing.Count == 0 ? "" : " (" + string.Join("; ", missing) + ")";
        if (list == null)
        {
            return new NameListPick(null, NoListYet);
        }

        return new NameListPick(list, "from the default list" + note);
    }

    // The library's list of that name; when the name is set but the list
    // is not on this computer, a note is added and null returned.
    private static NameList? FindOrNote(NameLibrary library, string listName, string reason, List<string> missing)
    {
        if (listName.Length == 0)
        {
            return null;
        }

        NameList? list = library.Find(listName);
        if (list == null)
        {
            missing.Add(reason + " names the list '" + listName + "', which is not on this computer");
        }

        return list;
    }

    private static void AddIfFound(List<Character> people, Character? someone)
    {
        if (someone != null)
        {
            people.Add(someone);
        }
    }
}
