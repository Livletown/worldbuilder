// BloodLine.cs
//
// WHAT: the family of an office holder in the order in which they succeed, for
// the rules that follow the family tree (SuccessionLaw.cs). Dead people are
// listed too: whoever reads the list leaves them out (NextHolder.cs).
//
// HOW: first all the descendants, one child after the other, each with their
// whole line before the next child. Then the same from the parents (the
// brothers and sisters and their lines), from the grandparents (uncles, aunts
// and cousins), and so on. Nobody is listed twice.
//
// WHICH PARENT FIRST: the one who held the same office, because the right to it
// came through them (inferred); else the father, or the mother when women come
// first. Parents and grandparents themselves are not listed: an office does not
// go back up (inferred).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>A relative, with the way from the holder: steps up to the shared ancestor, then down.</summary>
/// <param name="Person">The relative.</param>
/// <param name="Up">Steps up from the holder (0 for a descendant).</param>
/// <param name="Down">Steps down to the relative (1 or more).</param>
internal sealed record BloodRelative(Character Person, int Up, int Down);

/// <summary>Lists the family of a holder in the order of succession (see the file header).</summary>
internal sealed class BloodLine
{
    private readonly CharacterBook book;
    private readonly SuccessionLaw law;
    private readonly HashSet<string> heldBefore = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
    private readonly List<BloodRelative> found = new List<BloodRelative>();

    private BloodLine(CharacterBook book, SuccessionLaw law, string functionId)
    {
        this.book = book;
        this.law = law;
        foreach (Holding holding in book.HoldingsOf(functionId))
        {
            heldBefore.Add(holding.CharacterId);
        }
    }

    /// <summary>The relatives of a holder, the first in line first.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="holder">The holder who leaves.</param>
    /// <param name="functionId">The office.</param>
    /// <param name="law">The law of succession; its rule must follow the family tree.</param>
    /// <returns>A new list, the dead included.</returns>
    public static List<BloodRelative> Of(CharacterBook book, Character holder, string functionId, SuccessionLaw law)
    {
        BloodLine line = new BloodLine(book, law, functionId);
        if (law.Rule == SuccessionRule.ClosestRelative)
        {
            return Sorted(line.NearestWays(holder), relative => relative.Up + relative.Down, byAge: true);
        }

        line.Walk(holder);
        if (law.Rule == SuccessionRule.BrothersFirst)
        {
            // Relatives who married each other: someone's generation is the one of their nearest way.
            Dictionary<string, BloodRelative> nearest = new Dictionary<string, BloodRelative>(StringComparer.Ordinal);
            line.NearestWays(holder).ForEach(relative => nearest.Add(relative.Person.Id, relative));
            List<BloodRelative> relatives = line.found.ConvertAll(relative => nearest.GetValueOrDefault(relative.Person.Id, relative));
            return Sorted(relatives, GenerationPlace, byAge: false);
        }

        return line.found;
    }

    // Every relative with their shortest way: one step further at a time
    // ("breadth-first search"), so the first way found to someone is the shortest.
    // A way goes up to an ancestor first (Down = 0), then only down.
    private List<BloodRelative> NearestWays(Character holder)
    {
        HashSet<string> ancestors = new HashSet<string>(StringComparer.Ordinal) { holder.Id };
        Dictionary<string, BloodRelative> relatives = new Dictionary<string, BloodRelative>(StringComparer.Ordinal);
        Queue<BloodRelative> toLookAt = new Queue<BloodRelative>();
        toLookAt.Enqueue(new BloodRelative(holder, 0, 0));
        while (toLookAt.Count > 0)
        {
            BloodRelative from = toLookAt.Dequeue();
            foreach (Character child in ChildrenInOrder(from.Person))
            {
                BloodRelative found = new BloodRelative(child, from.Up, from.Down + 1);
                if (relatives.TryAdd(child.Id, found))
                {
                    toLookAt.Enqueue(found);
                }
            }

            if (from.Down > 0)
            {
                continue;  // already on the way down
            }

            foreach (Character parent in ParentsOf(from.Person))
            {
                if (ancestors.Add(parent.Id))
                {
                    toLookAt.Enqueue(new BloodRelative(parent, from.Up + 1, 0));
                }
            }
        }

        // The holder and the ancestors are their parents' children too, but are not listed (see the file header).
        List<BloodRelative> list = new List<BloodRelative>(relatives.Values);
        list.RemoveAll(relative => ancestors.Contains(relative.Person.Id));
        return list;
    }

    // From the holder upwards, one generation at a time.
    private void Walk(Character holder)
    {
        seen.Add(holder.Id);
        List<Character> generation = new List<Character> { holder };
        for (int up = 0; generation.Count > 0; up++)
        {
            foreach (Character ancestor in generation)
            {
                AddDescendants(ancestor, up, 1);
            }

            List<Character> above = new List<Character>();
            foreach (Character person in generation)
            {
                foreach (Character parent in ParentsOf(person))
                {
                    if (seen.Add(parent.Id))
                    {
                        above.Add(parent);
                    }
                }
            }

            generation = above;
        }
    }

    private void AddDescendants(Character parent, int up, int down)
    {
        foreach (Character child in ChildrenInOrder(parent))
        {
            if (seen.Add(child.Id))
            {
                found.Add(new BloodRelative(child, up, down));
                AddDescendants(child, up, down + 1);
            }
        }
    }

    // The children who count, the first in line first.
    private List<Character> ChildrenInOrder(Character parent)
    {
        List<Character> children = book.ChildrenOf(parent.Id, adoptive: false);  // by birth, unknown births last
        if (law.Adopted)
        {
            children.AddRange(book.ChildrenOf(parent.Id, adoptive: true));
        }

        children.RemoveAll(child => (child.OutOfWedlock && !law.OutOfWedlock) || !SexCounts(law, child.Sex));
        bool youngestFirst = law.Rule == SuccessionRule.YoungestChild;
        return StableSort(children, (a, b) =>
        {
            int bySex = SexPlace(law, a.Sex).CompareTo(SexPlace(law, b.Sex));
            if (bySex != 0)
            {
                return bySex;
            }

            bool bothKnown = a.Birth.Number != null && b.Birth.Number != null;
            return youngestFirst && bothKnown ? CharacterBook.CompareByBirth(b, a) : CharacterBook.CompareByBirth(a, b);
        });
    }

    // The parents through whom the right to the office may go up (see the file header).
    private List<Character> ParentsOf(Character person)
    {
        List<Character> parents = new List<Character>();
        bool motherFirst = law.Sexes is SuccessionSexes.WomenFirst or SuccessionSexes.WomenOnly;
        foreach (string? id in motherFirst ? new[] { person.MotherId, person.FatherId } : new[] { person.FatherId, person.MotherId })
        {
            AddParent(parents, id);
        }

        if (law.Adopted)
        {
            foreach (string id in person.AdoptiveParentIds)
            {
                AddParent(parents, id);
            }
        }

        return StableSort(parents, (a, b) => heldBefore.Contains(b.Id).CompareTo(heldBefore.Contains(a.Id)));
    }

    private void AddParent(List<Character> parents, string? id)
    {
        Character? parent = book.Find(id);
        if (parent != null && SexCounts(law, parent.Sex))
        {
            parents.Add(parent);
        }
    }

    /// <summary>False when the law leaves out everyone of this sex.</summary>
    /// <param name="law">The law of succession.</param>
    /// <param name="sex">The sex; an unknown one is left out as soon as only men or only women count.</param>
    /// <returns>True or false.</returns>
    public static bool SexCounts(SuccessionLaw law, Sex sex)
    {
        return law.Sexes switch
        {
            SuccessionSexes.MenOnly => sex == Sex.Male,
            SuccessionSexes.WomenOnly => sex == Sex.Female,
            _ => true,
        };
    }

    /// <summary>0 for the sex that comes first, 1 for the other one; always 0 when they are alike.</summary>
    /// <param name="law">The law of succession.</param>
    /// <param name="sex">The sex.</param>
    /// <returns>0 or 1.</returns>
    public static int SexPlace(SuccessionLaw law, Sex sex)
    {
        return law.Sexes switch
        {
            SuccessionSexes.MenFirst => sex == Sex.Male ? 0 : 1,
            SuccessionSexes.WomenFirst => sex == Sex.Female ? 0 : 1,
            _ => 0,
        };
    }

    // "Brothers first": the holder's own generation, then the next ones, then the older ones.
    private static int GenerationPlace(BloodRelative relative)
    {
        int generation = relative.Down - relative.Up;  // 0 for a brother, 1 for a child, -1 for an uncle
        return generation >= 0 ? generation : 1000 - generation;
    }

    private static List<BloodRelative> Sorted(List<BloodRelative> relatives, Func<BloodRelative, int> placeOf, bool byAge)
    {
        return StableSort(relatives, (a, b) =>
        {
            int byPlace = placeOf(a).CompareTo(placeOf(b));
            return byPlace != 0 || !byAge ? byPlace : CharacterBook.CompareByBirth(a.Person, b.Person);
        });
    }

    /// <summary>
    /// A sorted copy where equal items keep their order (List.Sort may swap them).
    /// </summary>
    /// <typeparam name="T">The kind of items.</typeparam>
    /// <param name="items">The items.</param>
    /// <param name="compare">Compares two of them.</param>
    /// <returns>A new list.</returns>
    public static List<T> StableSort<T>(List<T> items, Comparison<T> compare)
    {
        List<int> order = new List<int>();
        for (int i = 0; i < items.Count; i++)
        {
            order.Add(i);
        }

        order.Sort((a, b) =>
        {
            int result = compare(items[a], items[b]);
            return result != 0 ? result : a.CompareTo(b);
        });
        return order.ConvertAll(i => items[i]);
    }
}
