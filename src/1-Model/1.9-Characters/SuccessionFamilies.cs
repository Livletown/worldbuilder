// SuccessionFamilies.cs
//
// WHAT: prepares the tree of the people who held one office ("See
// succession", 0.82.0): which holders are of one family, and what is written on
// each holder's box ("2 · 1032 to 1050").
//
// ONE FAMILY: two holders with at most MostTies ties between them (a tie is
// parent and child, or husband and wife), or both tied so to a third one, and so
// on. WHY A LIMIT: in a map of intermarried families everyone is tied to
// everyone; a chain of fifteen strangers between two kings explains nothing.
//
// HOW: from each holder, one tie further at a time ("breadth-first search"),
// the other holders in reach are noted. Holders tied together get the same
// group ("connected components").

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>Groups the holders of an office by family (see the file header).</summary>
public static class SuccessionFamilies
{
    /// <summary>The most ties between two holders shown in one family (inferred: a fifth cousin is 12 ties away).</summary>
    public const int MostTies = 12;

    /// <summary>The holders of an office, each once, in the order in which they first held it.</summary>
    /// <param name="book">The book.</param>
    /// <param name="functionId">The office's ID.</param>
    /// <returns>The people's IDs (people no longer on the map are left out).</returns>
    public static List<string> HoldersOf(CharacterBook book, string functionId)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<string> holders = new List<string>();
        foreach (Holding holding in book.HoldingsInOrder(functionId))
        {
            if (book.Find(holding.CharacterId) != null && !holders.Contains(holding.CharacterId))
            {
                holders.Add(holding.CharacterId);
            }
        }

        return holders;
    }

    /// <summary>What is written on the box of each holder: their number in the succession and their years.</summary>
    /// <param name="book">The book.</param>
    /// <param name="functionId">The office's ID.</param>
    /// <returns>Person to words. Example: "2 · 1032 to 1050"; someone who came back: "1, 3 · 1000 to 1010, 1020 to 1031".</returns>
    public static Dictionary<string, string> MarksOf(CharacterBook book, string functionId)
    {
        ArgumentNullException.ThrowIfNull(book);
        Dictionary<string, string> numbers = new Dictionary<string, string>(StringComparer.Ordinal);
        Dictionary<string, string> years = new Dictionary<string, string>(StringComparer.Ordinal);
        int number = 0;
        foreach (Holding holding in book.HoldingsInOrder(functionId))
        {
            Character? holder = book.Find(holding.CharacterId);
            if (holder == null)
            {
                continue;
            }

            number++;

            // The office ends with the holder's life at the latest (Holding.cs).
            string when = (holding with { End = holding.LastNumber(holder) }).NumbersInWords;
            bool again = numbers.ContainsKey(holder.Id);
            numbers[holder.Id] = again ? numbers[holder.Id] + ", " + number : number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            years[holder.Id] = again ? years[holder.Id] + ", " + when : when;
        }

        Dictionary<string, string> marks = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach ((string id, string text) in numbers)
        {
            marks[id] = text + " · " + years[id];
        }

        return marks;
    }

    /// <summary>The holders grouped by family; the groups and the people in them in the order of the holders.</summary>
    /// <param name="book">All characters and marriages.</param>
    /// <param name="holders">The holders (HoldersOf).</param>
    /// <returns>The groups, each with at least one holder.</returns>
    public static List<List<string>> Group(CharacterBook book, IReadOnlyList<string> holders)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(holders);
        Dictionary<string, HashSet<string>> ties = TiesOf(book);

        // Each holder's group; two groups become one when a tie is found.
        Dictionary<string, List<string>> groupOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (string holder in holders)
        {
            groupOf[holder] = new List<string> { holder };
        }

        foreach (string holder in holders)
        {
            foreach (string near in WithinReach(ties, holder))
            {
                if (groupOf.TryGetValue(near, out List<string>? theirs) && theirs != groupOf[holder])
                {
                    List<string> mine = groupOf[holder];
                    mine.AddRange(theirs);
                    theirs.ForEach(id => groupOf[id] = mine);
                }
            }
        }

        List<List<string>> groups = new List<List<string>>();
        HashSet<List<string>> added = new HashSet<List<string>>();
        foreach (string holder in holders)
        {
            if (added.Add(groupOf[holder]))
            {
                HashSet<string> members = new HashSet<string>(groupOf[holder], StringComparer.Ordinal);
                groups.Add(new List<string>(holders).FindAll(members.Contains));
            }
        }

        return groups;
    }

    // Everyone at most MostTies ties away from a person.
    private static HashSet<string> WithinReach(Dictionary<string, HashSet<string>> ties, string from)
    {
        HashSet<string> reached = new HashSet<string>(StringComparer.Ordinal) { from };
        List<string> edge = new List<string> { from };
        for (int distance = 1; distance <= MostTies && edge.Count > 0; distance++)
        {
            List<string> next = new List<string>();
            foreach (string id in edge)
            {
                if (ties.TryGetValue(id, out HashSet<string>? relatives))
                {
                    foreach (string relative in relatives)
                    {
                        if (reached.Add(relative))
                        {
                            next.Add(relative);
                        }
                    }
                }
            }

            edge = next;
        }

        return reached;
    }

    // Person -> the people one tie away: the same ties as TreeGrower.Reach
    // follows without brothers and sisters (who are two ties away, through a parent).
    private static Dictionary<string, HashSet<string>> TiesOf(CharacterBook book)
    {
        Dictionary<string, HashSet<string>> ties = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        void Tie(string? one, string? other)
        {
            if (book.Find(one) == null || book.Find(other) == null)
            {
                return;
            }

            foreach ((string from, string to) in new[] { (one!, other!), (other!, one!) })
            {
                if (!ties.TryGetValue(from, out HashSet<string>? relatives))
                {
                    relatives = new HashSet<string>(StringComparer.Ordinal);
                    ties.Add(from, relatives);
                }

                relatives.Add(to);
            }
        }

        foreach (Character person in book.Characters)
        {
            person.AllParentIds().ForEach(parentId => Tie(parentId, person.Id));
            Tie(person.FatherId, person.MotherId);
        }

        foreach (Marriage marriage in book.Marriages)
        {
            Tie(marriage.FirstId, marriage.SecondId);
        }

        return ties;
    }
}
