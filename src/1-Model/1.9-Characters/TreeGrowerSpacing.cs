// TreeGrowerSpacing.cs
//
// WHAT: another part of the TreeGrower class ("partial class"): how far
// apart the people of each row stand. The ORDER of a row is already chosen
// (TreeGrowerPlaces.cs); here only the distances change:
//   - parents and their children pull each other: children stand under the
//     middle of their parents, parents above the middle of their children;
//   - husband and wife pull each other side by side, more strongly;
//   - boxes never overlap: two neighbours are at least one box width apart,
//     a little more when they are not of the same family.
//
// HOW: row after row, down then up, several times ("sweeps"). In a row,
// each person has a wished place, the average of what pulls them. The
// places nearest to the wishes that keep the order and the distances are
// found by joining neighbours that would overlap into a block, placed at
// the average of its members' wishes: the "pool adjacent violators" method
// (Ayer and others, 1955; Barlow and others, 1972), exact and fast.
// Drawing a graph in rows, order first and distances after, is the method
// of Sugiyama, Tagawa and Toda (1981).
//
// Plain arithmetic only, so every computer gives the same picture.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The part of the TreeGrower that chooses distances (see the file header).</summary>
internal sealed partial class TreeGrower
{
    // Enough for the places to settle to a small part of a box in trees of a
    // few hundred people; most trees settle sooner (SmallMove).
    private const int MaxSweeps = 80;

    // Between two steps, the places only serve to choose where the next
    // people go: a rough spacing is enough, and keeps a tree of many steps fast.
    private const int RoughSweeps = 6;

    // When nobody moves more than this in a sweep (in box widths), the places have settled.
    private const double SmallMove = 0.002;

    // How much a husband or wife pulls, compared with a parent or the children (1).
    private const double PartnerPull = 3;

    // The gap between neighbours of different families, in box widths.
    private const double StrangerGap = 1.25;

    // Parents shown and their children shown.
    private sealed class Family
    {
        public List<Person> Parents { get; } = new List<Person>();

        public List<Person> Children { get; } = new List<Person>();

        // The average places, kept because every child and every parent asks for them.
        public double ParentsMiddle { get; private set; }

        public double ChildrenMiddle { get; private set; }

        public void FindMiddles()
        {
            ParentsMiddle = Middle(Parents);
            ChildrenMiddle = Middle(Children);
        }
    }

    // Neighbours joined because they would overlap: they move as one.
    private sealed class Block
    {
        public double WishSum { get; set; }

        public double PullSum { get; set; }

        public int Count { get; set; }

        public double Place
        {
            get { return WishSum / PullSum; }
        }
    }

    // Spaces every row (see the file header), with at most this many sweeps.
    private void Space(int maxSweeps)
    {
        List<Family> families = FindFamilies();
        List<List<Person>> down = new List<List<Person>>();
        foreach (List<Person> row in rows.Values)
        {
            if (row.Count > 0)
            {
                down.Add(row);
            }
        }

        Dictionary<Person, List<Family>> asParent = new Dictionary<Person, List<Family>>();
        Dictionary<Person, List<Family>> asChild = new Dictionary<Person, List<Family>>();
        foreach (Family family in families)
        {
            family.Parents.ForEach(parent => ListOf(asParent, parent).Add(family));
            family.Children.ForEach(child => ListOf(asChild, child).Add(family));
        }

        families.ForEach(family => family.FindMiddles());
        double moved = double.MaxValue;
        for (int sweep = 0; sweep < maxSweeps && moved > SmallMove; sweep++)
        {
            moved = 0;
            foreach (List<Person> row in down)
            {
                moved = Math.Max(moved, SpaceRow(row, asParent, asChild));
            }

            for (int i = down.Count - 1; i >= 0; i--)
            {
                moved = Math.Max(moved, SpaceRow(down[i], asParent, asChild));
            }
        }
    }

    // One row: the wished places, then the nearest ones without overlap.
    // Returns how far the person who moved most went.
    private double SpaceRow(List<Person> row, Dictionary<Person, List<Family>> asParent, Dictionary<Person, List<Family>> asChild)
    {
        // "offsets[i]": how far right of the first person number i stands at
        // least. Wishes minus offsets must then only never decrease.
        double[] offsets = new double[row.Count];
        List<Block> blocks = new List<Block>();
        for (int i = 0; i < row.Count; i++)
        {
            offsets[i] = i == 0 ? 0 : offsets[i - 1] + (BelongTogether(row[i - 1], row[i]) ? 1 : StrangerGap);
            (double wishSum, double pullSum) = WishOf(row, i, asParent, asChild);
            blocks.Add(new Block { WishSum = wishSum - offsets[i] * pullSum, PullSum = pullSum, Count = 1 });
            while (blocks.Count > 1 && blocks[^2].Place > blocks[^1].Place)
            {
                Block last = blocks[^1];
                blocks.RemoveAt(blocks.Count - 1);
                blocks[^1].WishSum += last.WishSum;
                blocks[^1].PullSum += last.PullSum;
                blocks[^1].Count += last.Count;
            }
        }

        int index = 0;
        double moved = 0;
        HashSet<Family> touched = new HashSet<Family>();
        foreach (Block block in blocks)
        {
            for (int i = 0; i < block.Count; i++)
            {
                Person person = row[index];
                double place = block.Place + offsets[index];
                moved = Math.Max(moved, Math.Abs(place - person.X));
                person.X = place;
                touched.UnionWith(asParent.GetValueOrDefault(person) ?? new List<Family>());
                touched.UnionWith(asChild.GetValueOrDefault(person) ?? new List<Family>());
                index++;
            }
        }

        foreach (Family family in touched)
        {
            family.FindMiddles();
        }

        return moved;
    }

    // What pulls a person: the sum of the places wished, each times its pull, and the sum of the pulls.
    private (double WishSum, double PullSum) WishOf(List<Person> row, int index, Dictionary<Person, List<Family>> asParent, Dictionary<Person, List<Family>> asChild)
    {
        Person person = row[index];
        double wishSum = 0;
        double pullSum = 0;
        if (asChild.TryGetValue(person, out List<Family>? born))
        {
            foreach (Family family in born)
            {
                wishSum += family.ParentsMiddle;
                pullSum += 1;
            }
        }

        if (asParent.TryGetValue(person, out List<Family>? founded))
        {
            foreach (Family family in founded)
            {
                wishSum += family.ChildrenMiddle;
                pullSum += 1;
            }
        }

        // Husbands and wives stand side by side, so only neighbours are looked at.
        if (index > 0 && ArePartners(row[index - 1], person))
        {
            wishSum += PartnerPull * (row[index - 1].X + 1);
            pullSum += PartnerPull;
        }

        if (index + 1 < row.Count && ArePartners(person, row[index + 1]))
        {
            wishSum += PartnerPull * (row[index + 1].X - 1);
            pullSum += PartnerPull;
        }

        // Nobody pulls: brothers and sisters whose parents are hidden stay
        // near their neighbour, anyone else near where they are.
        if (pullSum == 0)
        {
            Person? near = index > 0 && BelongTogether(row[index - 1], person) ? row[index - 1]
                : index + 1 < row.Count && BelongTogether(person, row[index + 1]) ? row[index + 1] : null;
            return (near == null ? person.X : near.X, 1);
        }

        return (wishSum, pullSum);
    }

    // The families between people shown, by birth and by adoption.
    private List<Family> FindFamilies()
    {
        Dictionary<string, Family> byParents = new Dictionary<string, Family>(StringComparer.Ordinal);
        List<Family> families = new List<Family>();
        foreach (List<Person> row in rows.Values)
        {
            foreach (Person child in row)
            {
                AddToFamily(child, new[] { child.Character.FatherId, child.Character.MotherId }, "birth", byParents, families);
                AddToFamily(child, child.Character.AdoptiveParentIds, "adoption", byParents, families);
            }
        }

        return families;
    }

    private void AddToFamily(Person child, IEnumerable<string?> parentIds, string tie, Dictionary<string, Family> byParents, List<Family> families)
    {
        List<Person> parents = new List<Person>();
        string key = tie;
        foreach (string? parentId in parentIds)
        {
            if (parentId != null && shown.TryGetValue(parentId, out Person? parent))
            {
                parents.Add(parent);
                key += "|" + parentId;
            }
        }

        if (parents.Count == 0)
        {
            return;
        }

        if (!byParents.TryGetValue(key, out Family? family))
        {
            family = new Family();
            family.Parents.AddRange(parents);
            byParents.Add(key, family);
            families.Add(family);
        }

        family.Children.Add(child);
    }

    // The average place of some people.
    private static double Middle(List<Person> people)
    {
        double sum = 0;
        foreach (Person person in people)
        {
            sum += person.X;
        }

        return sum / people.Count;
    }

    private static List<Family> ListOf(Dictionary<Person, List<Family>> lists, Person person)
    {
        if (!lists.TryGetValue(person, out List<Family>? list))
        {
            list = new List<Family>();
            lists.Add(person, list);
        }

        return list;
    }
}
